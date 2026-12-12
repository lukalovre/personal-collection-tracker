using System;
using System.Collections.ObjectModel;
using System.Linq;
using Avalonia.Collections;
using CollectionTracker.Repositories;
using ReactiveUI;
using Repositories;

namespace CollectionTracker.ViewModels;

public partial class BooksViewModel : ItemViewModel<Book, BookGridItem, BookItem>
{
    public ObservableCollection<string> BookTypeOptions { get; } = ["Beletristika", "Stručna", "Dečija", "Ostalo"];
    public DataGridCollectionView GridItemsView { get; }
    public DataGridCollectionView GridItemsBookmarkedView { get; }
    public DataGridCollectionView BeletristikaGridItems { get; }
    public DataGridCollectionView DecijaGridItems { get; }
    public DataGridCollectionView OstaloGridItems { get; }
    public DataGridCollectionView StrucnaGridItems { get; }

    private string _searchFilter = string.Empty;
    private int _selectedBookTabIndex;

    public int SelectedBookTabIndex
    {
        get => _selectedBookTabIndex;
        set => this.RaiseAndSetIfChanged(ref _selectedBookTabIndex, value);
    }

    public BooksViewModel(IDatasource datasource, IExternal<Book> external)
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
        BeletristikaGridItems = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is BookGridItem book && book.Type == "Beletristika"
        };
        DecijaGridItems = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is BookGridItem book && book.Type == "Dečija"
        };
        OstaloGridItems = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is BookGridItem book && book.Type == "Ostalo"
        };
        StrucnaGridItems = new DataGridCollectionView(GridItemsView)
        {
            Filter = item => item is BookGridItem book && book.Type == "Stručna"
        };

        GridFiltersChanged += RefreshSearchFilters;
    }

    protected override bool UsesCollectionViewFiltering => true;

    public override float AmountToMinutesModifier => 2f;

    public BookTypes BookTypesCount => GetDoneStatus();

    public record BookTypes
    {
        public int Strucna { get; set; }
        public int Beletristika { get; set; }
        public int Decija { get; set; }
        public int Ostalo { get; set; }
    }

    private BookTypes GetDoneStatus()
    {
        return new BookTypes
        {
            Beletristika = _itemList.Count(o => o.Type == "Beletristika"),
            Strucna = _itemList.Count(o => o.Type == "Stručna"),
            Decija = _itemList.Count(o => o.Type == "Dečija"),
            Ostalo = _itemList.Count(o => o.Type == "Ostalo"),
        };
    }

    public override BookGridItem Convert(int index, Book i)
    {
        return new BookGridItem(
            i.ID,
            GetDoneStatus(i),
            i.Title,
            i.Author,
            i.Year ?? 0,
            i.EminaRating,
            i.Pages ?? 0,
            i.Date,
            i.Type,
            i._1001 ?? false
        );
    }

    private void RefreshSearchFilters()
    {
        _searchFilter = SearchText.Trim();
        GridItemsView.Refresh();
        GridItemsBookmarkedView.Refresh();
    }

    private bool MatchesSearch(object? item)
    {
        if (item is not BookGridItem book)
        {
            return false;
        }

        if (string.IsNullOrEmpty(_searchFilter))
        {
            return true;
        }

        return SearchMatches(book.Title)
            || SearchMatches(book.Author)
            || SearchMatches(book.Year)
            || SearchMatches(book.Rating)
            || SearchMatches(book.Pages)
            || SearchMatches(book.LastDate)
            || SearchMatches(book.Type)
            || SearchMatches(book._1001);
    }

    private bool SearchMatches(object? value)
    {
        return value?.ToString()?.Contains(_searchFilter, StringComparison.OrdinalIgnoreCase) == true;
    }
}
