using System;
using System.Threading.Tasks;
using CollectionTracker.Repositories.External;
using Repositories;

namespace CollectionTracker.Repositories;

public class BookExternal : IExternal<Book>
{
    public async Task<Book> GetItem(string url)
    {
        url = HtmlHelper.CleanUrl(url);

        if (url.Contains(Goodreads.UrlIdentifier, StringComparison.OrdinalIgnoreCase))
        {
            var item = await Goodreads.GetGoodredsItem<Book>(url);

            return new Book
            {
                Title = item.Title,
                Author = item.Writer,
                Year = item.Year,
                Pages = item.Pages,
                ExternalID = item.GoodreadsID.ToString()
            };
        }

        if (url.Contains(OpenLibrary.UrlIdentifier, StringComparison.OrdinalIgnoreCase))
        {
            var item = await OpenLibrary.GetOpenLibraryItem<Book>(url);

            return new Book
            {
                Title = item.Title,
                Author = item.Author,
                Year = item.Year,
                Pages = item.Pages,
                ExternalID = item.Link
            };
        }

        return new Book();
    }
}
