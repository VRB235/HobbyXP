using System.Collections.ObjectModel;
using HobbyXP.Data;
using HobbyXP.Helpers;
using HobbyXP.Services.Abstractions;
using HobbyXP.Services.Messaging;
using HobbyXP.ViewModels.Common;

namespace HobbyXP.ViewModels.Settings;

public sealed class SettingsViewModel : LoadableViewModelBase
{
    private readonly IPlayerProfileService _playerProfileService;
    private readonly IDatabaseMaintenanceService _databaseMaintenanceService;
    private readonly IFileDialogService _fileDialogService;
    private readonly IMessageDialogService _messageDialogService;
    private readonly IModuleDisciplineService _moduleDisciplineService;
    private readonly IProfileRefreshMessenger _profileRefreshMessenger;
    private readonly IApplicationDataResetMessenger _applicationDataResetMessenger;

    private string _baseXpPerLevelText = "1000";
    private string _databasePath = string.Empty;
    private string _dataDirectory = string.Empty;
    private int _currentLevel = 1;
    private int _totalXp;

    public SettingsViewModel(
        IPlayerProfileService playerProfileService,
        IDatabaseMaintenanceService databaseMaintenanceService,
        IFileDialogService fileDialogService,
        IMessageDialogService messageDialogService,
        IModuleDisciplineService moduleDisciplineService,
        IProfileRefreshMessenger profileRefreshMessenger,
        IApplicationDataResetMessenger applicationDataResetMessenger)
    {
        _playerProfileService = playerProfileService;
        _databaseMaintenanceService = databaseMaintenanceService;
        _fileDialogService = fileDialogService;
        _messageDialogService = messageDialogService;
        _moduleDisciplineService = moduleDisciplineService;
        _profileRefreshMessenger = profileRefreshMessenger;
        _applicationDataResetMessenger = applicationDataResetMessenger;

        DisciplineModules = new ObservableCollection<ModuleDisciplineItemViewModel>();

        SaveBaseXpPerLevelCommand = new AsyncRelayCommand(SaveBaseXpPerLevelAsync, CanSaveBaseXpPerLevel);
        ExportDatabaseCommand = new AsyncRelayCommand(ExportDatabaseAsync);
        ResetApplicationDataCommand = new AsyncRelayCommand(ResetApplicationDataAsync);
        ToggleModulePauseCommand = new AsyncRelayCommand(ToggleModulePauseAsync);
    }

    public ObservableCollection<ModuleDisciplineItemViewModel> DisciplineModules { get; }

    public bool HasDisciplineModules => DisciplineModules.Count > 0;

    public string BaseXpPerLevelText
    {
        get => _baseXpPerLevelText;
        set
        {
            if (!SetProperty(ref _baseXpPerLevelText, value))
                return;

            RefreshBaseXpValidation();
        }
    }

    public string DatabasePath
    {
        get => _databasePath;
        private set => SetProperty(ref _databasePath, value);
    }

    public string DataDirectory
    {
        get => _dataDirectory;
        private set => SetProperty(ref _dataDirectory, value);
    }

    public int CurrentLevel
    {
        get => _currentLevel;
        private set => SetProperty(ref _currentLevel, value);
    }

    public int TotalXp
    {
        get => _totalXp;
        private set => SetProperty(ref _totalXp, value);
    }

    public string ProfileSummary =>
        $"{GlobalLevelTitles.FormatLevelLabel(CurrentLevel)} · {TotalXp:N0} XP acumulados";

    public AsyncRelayCommand SaveBaseXpPerLevelCommand { get; }

    public AsyncRelayCommand ExportDatabaseCommand { get; }

    public AsyncRelayCommand ResetApplicationDataCommand { get; }

    public AsyncRelayCommand ToggleModulePauseCommand { get; }

    protected override async Task LoadCoreAsync()
    {
        DatabasePath = DatabaseConstants.GetDatabasePath();
        DataDirectory = DatabaseConstants.GetDatabaseDirectory();

        var profile = await _playerProfileService.GetProfileAsync();
        var progress = await _playerProfileService.GetLevelProgressAsync();
        var pauseStates = await _moduleDisciplineService.GetPauseStatesAsync();

        BaseXpPerLevelText = profile.BaseXpPerLevel.ToString();
        CurrentLevel = progress.CurrentLevel;
        TotalXp = progress.TotalXp;

        DisciplineModules.Clear();
        foreach (var source in WeeklyQuotaRules.TrackedSources)
        {
            DisciplineModules.Add(new ModuleDisciplineItemViewModel(
                source,
                HobbyProgressCatalog.GetDisplayName(source),
                pauseStates.GetValueOrDefault(source, false)));
        }

        ClearValidation();
        RefreshBaseXpValidation();
        OnPropertyChanged(nameof(ProfileSummary));
        OnPropertyChanged(nameof(HasDisciplineModules));
    }

    private async Task SaveBaseXpPerLevelAsync()
    {
        if (!CanSaveBaseXpPerLevel())
        {
            RefreshBaseXpValidation();
            return;
        }

        await RunBusyAsync(async () =>
        {
            var validation = FormValidation.RequirePositiveInt(BaseXpPerLevelText, "El XP base por nivel", out var baseXp);
            if (!validation.IsValid)
            {
                ApplyValidation(validation);
                return;
            }

            await _playerProfileService.UpdateBaseXpPerLevelAsync(baseXp);
            ClearValidation();

            var progress = await _playerProfileService.GetLevelProgressAsync();
            CurrentLevel = progress.CurrentLevel;
            TotalXp = progress.TotalXp;
            OnPropertyChanged(nameof(ProfileSummary));

            StatusMessage = $"XP base por nivel actualizado a {baseXp:N0}.";
        }, "Guardando configuración…");
    }

    private async Task ExportDatabaseAsync()
    {
        var destinationPath = _fileDialogService.PickSaveFilePath(
            $"hobbyxp-backup-{DateTime.Now:yyyyMMdd-HHmm}.db",
            "Base de datos SQLite|*.db|Todos los archivos|*.*",
            "Exportar copia de la base de datos");

        if (string.IsNullOrWhiteSpace(destinationPath))
            return;

        await RunBusyAsync(async () =>
        {
            await _databaseMaintenanceService.ExportDatabaseAsync(destinationPath);
            StatusMessage = $"Copia exportada en:\n{destinationPath}";
        }, "Exportando base de datos…");
    }

    private async Task ResetApplicationDataAsync()
    {
        if (!_messageDialogService.Confirm(
                "Se eliminarán el historial de actividades, el XP, los niveles (global y por hobby) y las medallas ganadas.\n\n" +
                "Se conservan: catálogo de ejercicios, reglas de XP, definiciones de medallas, premios (vuelven a disponibles) y nombre/avatar/XP base.\n\n" +
                "Esta acción no se puede deshacer.",
                "Restablecer progreso"))
        {
            return;
        }

        await RunBusyAsync(async () =>
        {
            await _databaseMaintenanceService.ResetApplicationDataAsync();
            _profileRefreshMessenger.RequestRefresh();
            _applicationDataResetMessenger.NotifyReset();
            IsLoaded = false;
            await LoadAsync();
            StatusMessage = "Progreso restablecido. El catálogo de ejercicios se conservó.";
        }, "Restableciendo progreso…");
    }

    private bool CanSaveBaseXpPerLevel() =>
        FormValidation.RequirePositiveInt(BaseXpPerLevelText, "El XP base por nivel", out _).IsValid;

    private void RefreshBaseXpValidation()
    {
        var result = FormValidation.RequirePositiveInt(BaseXpPerLevelText, "El XP base por nivel", out _);
        RefreshValidation(result, SaveBaseXpPerLevelCommand);
    }

    private async Task ToggleModulePauseAsync(object? parameter)
    {
        if (parameter is not ModuleDisciplineItemViewModel item)
            return;

        var newState = !item.IsPaused;
        await RunBusyAsync(async () =>
        {
            await _moduleDisciplineService.SetPausedAsync(item.SourceType, newState);
            item.IsPaused = newState;
            _profileRefreshMessenger.RequestRefresh();
            StatusMessage = newState
                ? $"Disciplina pausada en {item.DisplayName}."
                : $"Disciplina reanudada en {item.DisplayName}.";
        }, newState ? "Pausando disciplina…" : "Reanudando disciplina…");
    }
}
