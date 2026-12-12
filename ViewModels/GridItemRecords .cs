using System;
using CollectionTracker.Models;

public record BookGridItem(int ID, bool Done, string Title, string Author, int Year, int? Rating, int Pages, DateTime? LastDate, string Type, bool? _1001) : IGridItem;
public record ComicGridItem(int ID, bool Done, string Title, string Writer, int? Chapter, int Pages, int? Rating) : IGridItem;
public record GameGridItem(int ID, bool Done, string Title, int Year, string Platform, string Client, int HLTB, DateTime? Purchased, bool PhysicalCopy) : IGridItem;
public record MovieGridItem(int ID, bool Done, string Title, string Director, int Year, int Rating) : IGridItem;
public record MusicGridItem(int ID, bool Done, string Artist, string Title, int Year, int Minutes, bool Bookmarked, int Played, string Format) : IGridItem;
public record SongGridItem(int ID, bool Done, string Artist, string Title, int Year, int Times, bool Bookmarked) : IGridItem;
public record MusicVideoGridItem(int ID, bool Done, string Author, string Title, int Year, int Runtime, bool Bookmarked) : IGridItem;
public record ClipGridItem(int ID, bool Done, string Author, string Title, int Year, int Runtime, bool Bookmarked) : IGridItem;
public record TVShowGridItem(int ID, bool Done, string Title, int Season, int Episode, DateTime? LastDate, int DaysAgo) : IGridItem;
public record StandupGridItem(int ID, bool Done, string Title, int Season, int Episode, DateTime? LastDate, int DaysAgo) : IGridItem;
public record WorkGridItem(int ID, bool Done, string Title, string Type, int Minutes, DateTime? Date) : IGridItem;
public record LibraryGridItem(int ID, string Title, string Type, string Person, DateTime LentDate) : IGridItem;
public record LibrarySearchGridItem(int ID, string Type, string Title) : IGridItem;
public record MagazineGridItem(int ID, bool Done, string Title, int Issue, DateTime? LastDate) : IGridItem;
public record ConsoleGridItem(int ID, bool Done, string Title, int? Year, string Condition, string Type, string Generation, string Controllers, string Games, DateTime? Date) : IGridItem;
public record DonationGridItem(int ID, string Link, string Title, float? PriceInRSD, string Currency, float? Price, string Comment, string ExternalID, bool? Bookmarked) : IGridItem;