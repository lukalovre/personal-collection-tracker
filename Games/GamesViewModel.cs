using System;
using System.Linq;
using Avalonia.Collections;
using CollectionTracker.Repositories;
using ReactiveUI;
using Repositories;

namespace CollectionTracker.ViewModels;

public partial class GamesViewModel : ItemViewModel<Game, GameGridItem, GameItem>
{
    public DataGridCollectionView GridItemsView { get; }
    public DataGridCollectionView GridItemsBookmarkedView { get; }
    public DataGridCollectionView PhysicalCopyGames { get; }
    public DataGridCollectionView ClientGames { get; }
    public DataGridCollectionView PlatformGames { get; }

    private string _searchFilter = string.Empty;

    private string _selectedClient = nameof(eGameClientTypes.GOG);
    public string SelectedClient
    {
        get => _selectedClient;
        set
        {
            if (!string.Equals(_selectedClient, value, StringComparison.Ordinal))
            {
                this.RaiseAndSetIfChanged(ref _selectedClient, value);
                ClientGames.Refresh();
            }
        }
    }

    private string _selectedPlatform = nameof(eGamePlatformTypes.PC);
    public string SelectedPlatform
    {
        get => _selectedPlatform;
        set
        {
            if (!string.Equals(_selectedPlatform, value, StringComparison.Ordinal))
            {
                this.RaiseAndSetIfChanged(ref _selectedPlatform, value);
                PlatformGames.Refresh();
            }
        }
    }

    public GamesViewModel(IDatasource datasource, IExternal<Game> external)
        : base(datasource, external)
    {
        _searchFilter = SearchText.Trim();
        GridItemsView = new DataGridCollectionView(GridItems)
        {
            Filter = MatchesSearch
        };
        GridItemsBookmarkedView = new DataGridCollectionView(GridItemsBookmarked)
        {
            Filter = MatchesSearch
        };
        PhysicalCopyGames = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is GameGridItem game && game.PhysicalCopy
        };
        ClientGames = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is GameGridItem game
                && string.Equals(NormalizeOption(game.Client), NormalizeOption(SelectedClient), StringComparison.OrdinalIgnoreCase)
        };
        PlatformGames = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is GameGridItem game
                && string.Equals(NormalizeOption(game.Platform), NormalizeOption(SelectedPlatform), StringComparison.OrdinalIgnoreCase)
        };

        GridFiltersChanged += RefreshSearchFilters;
    }

    protected override bool UsesCollectionViewFiltering => true;

    public override GameGridItem Convert(int index, Game i)
    {
        return new GameGridItem(
            i.ID,
            GetDoneStatus(i),
            i.Title,
            i.Year,
            i.Platform,
            i.Client,
            i.HLTB,
            i.Date,
            i.PhysicalCopy);
    }

    private void RefreshSearchFilters()
    {
        _searchFilter = SearchText.Trim();
        GridItemsView.Refresh();
        GridItemsBookmarkedView.Refresh();
    }

    private bool MatchesSearch(object? item)
    {
        return item is GameGridItem game && MatchesSearch(game);
    }

    private bool MatchesSearch(GameGridItem game)
    {
        return string.IsNullOrEmpty(_searchFilter)
            || SearchMatches(game.Title)
            || SearchMatches(game.Year)
            || SearchMatches(game.Platform)
            || SearchMatches(game.Client)
            || SearchMatches(game.HLTB)
            || SearchMatches(game.Purchased)
            || SearchMatches(game.PhysicalCopy);
    }

    private bool SearchMatches(object? value)
    {
        return value?.ToString()?.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase) == true;
    }

    private static string NormalizeOption(string? value)
    {
        return string.Concat((value ?? string.Empty).Where(char.IsLetterOrDigit));
    }
}
