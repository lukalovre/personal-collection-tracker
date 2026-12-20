using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Reactive;
using System.Reactive.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CollectionTracker.Models;
using CollectionTracker.Repositories;
using DynamicData;
using ReactiveUI;
using Repositories;

namespace CollectionTracker.ViewModels;

public interface IImageImportTarget
{
    bool CanImportImage(bool isNewItem);
    void ImportImage(string sourcePath, bool isNewItem);
}

public class ItemViewModel<TItem, TGridItem, TEventItem> : ViewModelBase
    , IImageImportTarget
where TItem : IItem
where TGridItem : IGridItem
where TEventItem : IExternalItem
{
    public virtual float AmountToMinutesModifier => 1f;
    protected virtual bool UsesDoneList => true;
    protected virtual bool UsesCollectionViewFiltering => false;
    protected readonly IDatasource _datasource;
    private readonly IExternal<TItem> _external;
    private TGridItem _selectedGridItem = default!;
    protected List<TItem> _itemList = [];
    private bool _itemListLoaded;
    private List<TGridItem> _allGridItems = [];
    private List<TGridItem> _bookmarkedGridItems = [];

    public IEnumerable<string> DoneList { get; private set; } = [];

    private TItem _newItem = default!;
    private Bitmap? _itemImage;
    private Bitmap? _newItemImage;

    private TItem _selectedItem = default!;
    private int _addAmount;
    private string _addAmountString = string.Empty;
    private string _inputUrl = string.Empty;
    private string _searchText = string.Empty;
    private HashSet<string> _doneItemExternalIds = [];

    protected event Action? GridFiltersChanged;

    public int AddAmount
    {
        get => _addAmount;
        set { _addAmount = SetAmount(value); }
    }

    public string InputUrl
    {
        get => _inputUrl;
        set
        {
            this.RaiseAndSetIfChanged(ref _inputUrl, value);
            InputUrlChanged();
        }
    }

    public string AddAmountString
    {
        get => _addAmountString;
        set => this.RaiseAndSetIfChanged(ref _addAmountString, value);
    }

    public static ObservableCollection<string> MusicPlatformTypes =>
        new(
            Enum.GetValues(typeof(eGamePlatformTypes))
                .Cast<eGamePlatformTypes>()
                .Select(v => v.ToString())
        );

    public static ObservableCollection<PersonComboBoxItem> PeopleList => new(PeopleManager.Instance.GetComboboxList());

    public PersonComboBoxItem SelectedPerson { get; set; } = null!;

    public ObservableCollection<TGridItem> GridItems { get; set; }
    public ObservableCollection<TGridItem> GridItemsBookmarked { get; set; }

    public TItem SelectedItem
    {
        get => _selectedItem;
        set => this.RaiseAndSetIfChanged(ref _selectedItem, value);
    }

    public ReactiveCommand<Unit, Unit> AddItemClick { get; }
    public ReactiveCommand<Unit, Unit> DeleteItemClick { get; }
    public ReactiveCommand<Unit, Unit> IgnoreItemClick { get; }
    public ReactiveCommand<Unit, Unit> UpdateItemClick { get; }
    public ReactiveCommand<Unit, Unit> DuplicateClick { get; }
    public ReactiveCommand<Unit, Unit> AddEventClick { get; } = null!;
    public ReactiveCommand<Unit, Unit> Search { get; }
    public ReactiveCommand<Unit, Unit> OpenLink { get; }

    public TItem NewItem
    {
        get => _newItem;
        set => this.RaiseAndSetIfChanged(ref _newItem, value);
    }

    public Bitmap? Image
    {
        get => _itemImage;
        private set => this.RaiseAndSetIfChanged(ref _itemImage, value);
    }

    public Bitmap? NewImage
    {
        get => _newItemImage;
        private set => this.RaiseAndSetIfChanged(ref _newItemImage, value);
    }

    public TGridItem SelectedGridItem
    {
        get => _selectedGridItem;
        set
        {
            _selectedGridItem = value;
            SelectedItemChanged();
        }
    }

    public string SearchText
    {
        get => _searchText;
        set
        {
            this.RaiseAndSetIfChanged(ref _searchText, value);
            if (UsesCollectionViewFiltering)
            {
                GridFiltersChanged?.Invoke();
            }
            else
            {
                ApplyGridSearch();
            }
        }
    }

    public ObservableCollection<string> PlatformTypes { get; set; }
    public ObservableCollection<string> ClientTypes { get; set; }

    public ItemViewModel(IDatasource datasource, IExternal<TItem> external = null!)
    {
        _datasource = datasource;
        _external = external;

        GridItems = [];
        GridItemsBookmarked = [];
        ReloadData();

        AddItemClick = ReactiveCommand.Create(AddItemClickAction);
        DeleteItemClick = ReactiveCommand.Create(DeleteItemClickAction);
        IgnoreItemClick = ReactiveCommand.Create(IgnoreItemClickAction);
        UpdateItemClick = ReactiveCommand.Create(UpdateItemClickAction);
        DuplicateClick = ReactiveCommand.Create(DuplicateClickAction);
        Search = ReactiveCommand.Create(SearchAction);
        OpenLink = ReactiveCommand.Create(OpenLinkAction);

        SelectedGridItem = GridItems.LastOrDefault();
        NewItem = (TItem)Activator.CreateInstance(typeof(TItem));

        var itemTypeName = typeof(TItem).Name;
        PlatformTypes = ConvertPlatformTypes(itemTypeName);
        ClientTypes = ConvertClientTypes(itemTypeName);
    }

    private static ObservableCollection<string> ConvertPlatformTypes(string itemTypeName)
    {
        return itemTypeName switch
        {
            "Game" => new(Enum.GetValues(typeof(eGamePlatformTypes)).Cast<eGamePlatformTypes>().Select(v => v.ToString())),
            "Music" => new(Enum.GetValues(typeof(eMusicPlatformType)).Cast<eMusicPlatformType>().Select(v => v.ToString())),
            "Song" => new(Enum.GetValues(typeof(eMusicPlatformType)).Cast<eMusicPlatformType>().Select(v => v.ToString())),
            _ => []
        };
    }

    private static ObservableCollection<string> ConvertClientTypes(string itemTypeName)
    {
        return itemTypeName switch
        {
            "Game" => new(Enum.GetValues(typeof(eGameClientTypes)).Cast<eGameClientTypes>().Select(v => v.ToString())),
            "Music" => new(Enum.GetValues(typeof(eMusicPlatformType)).Cast<eMusicPlatformType>().Select(v => v.ToString())),
            "Song" => new(Enum.GetValues(typeof(eMusicPlatformType)).Cast<eMusicPlatformType>().Select(v => v.ToString())),
            _ => []
        };
    }

    private void DuplicateClickAction()
    {
        NewItem = SelectedItem;
        var selectedItemID = SelectedItem.ID;
        (NewItem as ICollection).Date = null;
        NewItem.ID = 0;

        if (!FileRepository.ImageExists<TItem>(selectedItemID))
        {
            return;
        }

        var tempDestinationFile = Paths.GetTempPath<TItem>();
        tempDestinationFile = $"{tempDestinationFile}.png";

        var imagePath = FileRepository.GetImagePath<TItem>(selectedItemID);

        File.Copy(imagePath, tempDestinationFile);
        NewImage = FileRepository.GetImageTemp<TItem>();
    }

    public virtual List<string> OpenLinkAlternativeParameters()
    {
        if (SelectedItem is null)
        {
            return [];
        }

        var searchParameters = new List<string>();
        foreach (var property in typeof(TItem).GetProperties())
        {
            if (property.Name is nameof(IItem.ID) or nameof(IItem.ExternalID) or nameof(IItem.Bookmarked)
                or "Comment" or "Date" or "Price" or "PriceInRSD" or "Link")
            {
                continue;
            }

            var value = property.GetValue(SelectedItem);
            if (value is string text)
            {
                if (!string.IsNullOrWhiteSpace(text) && !Uri.TryCreate(text, UriKind.Absolute, out _))
                {
                    searchParameters.AddRange(text.Split(' ', StringSplitOptions.RemoveEmptyEntries));
                }
            }
            else if (value is not null && property.Name is ("Year" or "Season" or "Episode" or "Issue" or "Chapter"))
            {
                searchParameters.Add(value.ToString()!);
            }
        }

        return searchParameters;
    }

    private void OpenLinkAction()
    {
        if (SelectedItem is null)
        {
            return;
        }

        HtmlHelper.OpenLink(SelectedItem.ExternalID, OpenLinkAlternativeParameters());
    }

    private void SearchAction()
    {
        SearchText = SearchText.Trim();
    }

    public async void InputUrlChanged()
    {
        var requestedUrl = InputUrl;
        if (string.IsNullOrWhiteSpace(requestedUrl))
        {
            return;
        }

        try
        {
            await Task.Delay(350);
            if (!string.Equals(requestedUrl, InputUrl, StringComparison.Ordinal))
            {
                return;
            }

            NewItem = await _external.GetItem(requestedUrl);
            if (!string.Equals(requestedUrl, InputUrl, StringComparison.Ordinal))
            {
                return;
            }

            NewImage = FileRepository.GetImageTemp<TItem>();
        }
        catch (HttpRequestException)
        {
            // Keep the current draft when the external source rejects the request.
        }
        finally
        {
            if (string.Equals(requestedUrl, InputUrl, StringComparison.Ordinal))
            {
                this.RaiseAndSetIfChanged(ref _inputUrl, string.Empty);
            }
        }
    }

    private int SetAmount(int value)
    {
        _addAmount = value;
        AddAmountString = $"    Adding {_addAmount} minutes";
        return value;
    }

    private void AddItemClickAction()
    {
        (NewItem as ICollection).Date = (NewItem as ICollection).Date ?? DateTime.Now;
        NewItem.Bookmarked = true;

        InvalidateItemListCache();
        _datasource.Add(NewItem);

        ReloadData();
        ClearNewItemControls();
    }

    private void IgnoreItemClickAction()
    {
        SelectedItem.Bookmarked = null;
        InvalidateItemListCache();
        _datasource.Update(SelectedItem);
        ReloadData();
        ClearNewItemControls();
    }

    private void DeleteItemClickAction()
    {
        if (SelectedItem is null)
        {
            return;
        }

        InvalidateItemListCache();
        _datasource.Delete(SelectedItem);
        SelectedGridItem = default!;
        SelectedItem = default!;
        ReloadData();
    }

    private void UpdateItemClickAction()
    {
        if (SelectedItem is null)
        {
            return;
        }

        InvalidateItemListCache();
        _datasource.Update(SelectedItem);
        ReloadData();
        ClearNewItemControls();
    }

    protected virtual async Task ReloadData()
    {
        _doneItemExternalIds = UsesDoneList
            ? _datasource.GetDoneList<TEventItem>().Select(o => o.ExternalID).ToHashSet()
            : [];
        DoneList = _doneItemExternalIds;

        _allGridItems = await LoadData();
        _bookmarkedGridItems = LoadDataBookmarked();

        if (UsesCollectionViewFiltering)
        {
            GridItems.Clear();
            GridItems.AddRange(_allGridItems);

            GridItemsBookmarked.Clear();
            GridItemsBookmarked.AddRange(_bookmarkedGridItems);
        }
        else
        {
            ApplyGridSearch();
        }
    }

    private void ClearNewItemControls()
    {
        NewItem = (TItem)Activator.CreateInstance(typeof(TItem));
        NewImage = default;
        SelectedPerson = default;
    }

    private async Task<List<TGridItem>> LoadData()
    {
        var items = GetItemList();

        return items
            .OrderByDescending(o => (o as ICollection)?.Date)
            .Select((o, i) => Convert(i, o))
            .ToList();
    }

    private List<TGridItem> LoadDataBookmarked()
    {
        var bookmarkedIds = GetItemList()
            .Where(o => o.Bookmarked ?? false)
            .Select(o => o.ID)
            .ToHashSet();

        return _allGridItems
            .Where(item => bookmarkedIds.Contains(item.ID))
            .ToList();
    }

    private List<TItem> GetItemList()
    {
        if (!_itemListLoaded)
        {
            _itemList = _datasource.GetList<TItem>();
            _itemListLoaded = true;
        }

        return _itemList;
    }

    private void InvalidateItemListCache()
    {
        _itemListLoaded = false;
    }

    public Task RefreshData()
    {
        InvalidateItemListCache();
        return ReloadData();
    }

    private void ApplyGridSearch()
    {
        var searchText = SearchText.Trim();

        GridItems.Clear();
        GridItems.AddRange(_allGridItems.Where(item => MatchesSearch(item, searchText)));

        GridItemsBookmarked.Clear();
        GridItemsBookmarked.AddRange(_bookmarkedGridItems.Where(item => MatchesSearch(item, searchText)));

    }

    private static bool MatchesSearch(TGridItem item, string searchText)
    {
        return string.IsNullOrEmpty(searchText)
            || typeof(TGridItem).GetProperties()
                .Where(property => property.Name != nameof(IGridItem.ID) && property.Name != "Done")
                .Select(property => property.GetValue(item)?.ToString())
                .Any(value => value?.Contains(searchText, StringComparison.OrdinalIgnoreCase) == true);
    }

    protected bool GetDoneStatus(TItem item)
    {
        if (string.IsNullOrEmpty(item?.ExternalID) || item.ExternalID == "0")
        {
            return false;
        }

        return _doneItemExternalIds.Contains(item.ExternalID);
    }

    public virtual TGridItem Convert(int index, TItem i)
    {
        return default;
    }

    public void SelectedItemChanged()
    {
        Image = null;

        if (SelectedGridItem == null)
        {
            return;
        }

        SelectedItem = _itemList.First(o => o.ID == SelectedGridItem.ID);
        Image = GetItemImage(SelectedGridItem);
    }

    protected virtual Bitmap? GetItemImage(TGridItem selectedGridItem)
    {
        var item = _itemList.First(o => o.ID == selectedGridItem.ID);
        return FileRepository.GetImage<TItem>(item.ID);
    }

    public bool CanImportImage(bool isNewItem)
    {
        return isNewItem
            ? NewItem is not null
            : SelectedItem is not null && SelectedItem.ID > 0;
    }

    public void ImportImage(string sourcePath, bool isNewItem)
    {
        if (!CanImportImage(isNewItem))
        {
            return;
        }

        if (isNewItem)
        {
            FileRepository.ImportTempImage<TItem>(sourcePath);
            NewImage = FileRepository.GetImageTemp<TItem>();
            return;
        }

        FileRepository.ImportImage<TItem>(sourcePath, SelectedItem.ID);
        Image = FileRepository.GetImage<TItem>(SelectedItem.ID);
    }
}
