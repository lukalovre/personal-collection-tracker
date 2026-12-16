using System;
using System.Collections.Generic;
using System.Linq;
using System.Reactive.Linq;
using Avalonia.Collections;
using CollectionTracker.Repositories;
using ReactiveUI;
using Repositories;

namespace CollectionTracker.ViewModels;

public partial class MusicViewModel : ItemViewModel<Music, MusicGridItem, MusicItem>
{
    public DataGridCollectionView GridItemsView { get; }
    public DataGridCollectionView GridItemsBookmarkedView { get; }
    public DataGridCollectionView DigitalGridItems { get; }
    public DataGridCollectionView CDGridItems { get; }
    public DataGridCollectionView CassetteGridItems { get; }
    public DataGridCollectionView VinylGridItems { get; }

    private string _searchFilter = string.Empty;

    public MusicViewModel(IDatasource datasource, IExternal<Music> external)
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
        DigitalGridItems = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is MusicGridItem music && FormatMatchesPlatform(music.Format, eMusicPlatformType.Digital)
        };
        CDGridItems = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is MusicGridItem music && FormatMatchesPlatform(music.Format, eMusicPlatformType.CD)
        };
        CassetteGridItems = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is MusicGridItem music && FormatMatchesPlatform(music.Format, eMusicPlatformType.Cassette)
        };
        VinylGridItems = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is MusicGridItem music && FormatMatchesPlatform(music.Format, eMusicPlatformType.Vinyl)
        };

        GridFiltersChanged += RefreshSearchFilters;
        this.WhenAnyValue(viewModel => viewModel.SelectedItem)
            .Subscribe(_ => this.RaisePropertyChanged(nameof(IsOpenLinkDeezer)));
    }

    protected override bool UsesCollectionViewFiltering => true;

    public bool IsOpenLinkDeezer => SelectedItem?.ExternalID.Contains("deezer.com", StringComparison.OrdinalIgnoreCase) == true;

    private static bool FormatMatchesPlatform(string format, eMusicPlatformType platform)
    {
        return platform == eMusicPlatformType.Digital
            ? format.StartsWith("Digital", StringComparison.Ordinal)
            : format == platform.ToString();
    }

    public override List<string> OpenLinkAlternativeParameters()
    {
        var openLinkParams = SelectedItem.Artist.Split(' ').ToList();
        openLinkParams.AddRange(SelectedItem.Title.Split(' '));
        openLinkParams.AddRange([SelectedItem.Year.ToString()]);

        return openLinkParams;
    }

    public override MusicGridItem Convert(int index, Music i)
    {
        return new MusicGridItem(
            i.ID,
            GetDoneStatus(i),
            i.Artist,
            i.Title,
            i.Year ?? 0,
            0,
            false,
            0,
            i.Format);
    }

    private void RefreshSearchFilters()
    {
        _searchFilter = SearchText.Trim();
        GridItemsView.Refresh();
        GridItemsBookmarkedView.Refresh();
    }

    private bool MatchesSearch(object? item)
    {
        if (item is not MusicGridItem music)
        {
            return false;
        }

        if (string.IsNullOrEmpty(_searchFilter))
        {
            return true;
        }

        return SearchMatches(music.Artist)
            || SearchMatches(music.Title)
            || SearchMatches(music.Year)
            || SearchMatches(music.Minutes)
            || SearchMatches(music.Bookmarked)
            || SearchMatches(music.Played);
    }

    private bool SearchMatches(object? value)
    {
        return value?.ToString()?.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase) == true;
    }
}
