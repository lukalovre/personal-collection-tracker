using System.Reactive;
using System.Threading.Tasks;
using CollectionTracker.Repositories;
using ReactiveUI;
using Repositories;

namespace CollectionTracker.ViewModels;

public class MainWindowViewModel : ViewModelBase
{
    private readonly IDatasource _statsDatasource = new TsvDatasource();
    private StatsViewModel _statsViewModel;

    public MoviesViewModel MoviesViewModel { get; } = new MoviesViewModel(new TsvDatasource(), new MovieExternal());
    public MusicViewModel MusicViewModel { get; } = new MusicViewModel(new TsvDatasource(), new MusicExternal());
    public WorkViewModel WorkViewModel { get; } = new WorkViewModel(new TsvDatasource());
    public BooksViewModel BooksViewModel { get; } = new BooksViewModel(new TsvDatasource(), new BookExternal());
    public MagazinesViewModel MagazinesViewModel { get; } = new MagazinesViewModel(new TsvDatasource());
    public ComicsViewModel ComicsViewModel { get; } = new ComicsViewModel(new TsvDatasource(), new ComicExternal());
    public GamesViewModel GamesViewModel { get; } = new GamesViewModel(new TsvDatasource(), new GameExternal());
    public ConsolesViewModel ConsolesViewModel { get; } = new ConsolesViewModel(new TsvDatasource());
    public DonationsViewModel DonationsViewModel { get; } = new DonationsViewModel(new TsvDatasource());
    public TVShowsViewModel TVShowsViewModel { get; } = new TVShowsViewModel(new TsvDatasource(), new TVShowExternal());
    public StandupViewModel StandupViewModel { get; } = new StandupViewModel(new TsvDatasource(), new StandupExternal());
    public SongsViewModel SongsViewModel { get; } = new SongsViewModel(new TsvDatasource(), new SongExternal());
    public MusicVideosViewModel MusicVideosViewModel { get; } = new MusicVideosViewModel(new TsvDatasource(), new MusicVideoExternal());
    public ClipsViewModel ClipsViewModel { get; } = new ClipsViewModel(new TsvDatasource(), new ClipsExternal());
    public LibraryViewModel LibraryViewModel { get; } = new LibraryViewModel(new TsvDatasource());
    public StatsViewModel StatsViewModel
    {
        get => _statsViewModel;
        private set => this.RaiseAndSetIfChanged(ref _statsViewModel, value);
    }
    public ApiIntegrationsSettingsViewModel ApiIntegrationsSettingsViewModel { get; } = new ApiIntegrationsSettingsViewModel();
    public ReactiveCommand<Unit, Unit> RefreshAllData { get; }

    public MainWindowViewModel()
    {
        _statsViewModel = new StatsViewModel(_statsDatasource);
        RefreshAllData = ReactiveCommand.CreateFromTask(RefreshAllDataAction);
    }

    private async Task RefreshAllDataAction()
    {
        await Task.WhenAll(
            BooksViewModel.RefreshData(),
            GamesViewModel.RefreshData(),
            MusicViewModel.RefreshData(),
            SongsViewModel.RefreshData(),
            TVShowsViewModel.RefreshData(),
            MoviesViewModel.RefreshData(),
            ComicsViewModel.RefreshData(),
            StandupViewModel.RefreshData(),
            MagazinesViewModel.RefreshData(),
            MusicVideosViewModel.RefreshData(),
            ClipsViewModel.RefreshData(),
            ConsolesViewModel.RefreshData(),
            DonationsViewModel.RefreshData(),
            WorkViewModel.RefreshData(),
            LibraryViewModel.RefreshData());

        StatsViewModel = new StatsViewModel(_statsDatasource);
    }
}
