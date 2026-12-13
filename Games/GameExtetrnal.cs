using System.Threading.Tasks;
using CollectionTracker.Repositories.External;
using Repositories;

namespace CollectionTracker.Repositories;

public class GameExternal : IExternal<Game>
{
    public async Task<Game> GetItem(string url)
    {
        url = HtmlHelper.CleanUrl(url);

        if (url.Contains(Igdb.UrlIdentifier))
        {
            var item = await Igdb.GetItem(url);

            return new Game
            {
                ExternalID = item.ExternalID.ToString(),
                Title = item.Title,
                Developer = item.Developer,
                Year = item.Year,
                HLTB = item.HLTB
            };
        }

        return new Game();
    }
}
