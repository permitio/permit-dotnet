using System.Text.Json;
using PermitSDK;
using PermitSDK.Internal;

namespace PermitTests;

public class PagingTests
{
    private const int Limit = 100;

    private static readonly Call ListUsers = new(Routes.Users.List);

    private static CancellationToken Stop => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Reads_pages_until_one_is_empty()
    {
        var list = new FakeList([1, 2], [3], [4, 5], []);
        Assert.Equal([1, 2, 3, 4, 5], await list.All().ToListAsync(Stop));
        Assert.Equal(
            [
                "?page=1&per_page=100",
                "?page=2&per_page=100",
                "?page=3&per_page=100",
                "?page=4&per_page=100",
            ],
            list.Requests
        );
    }

    [Fact]
    public async Task Does_not_trust_the_count_of_the_api()
    {
        var list = new FakeList([1, 2], [3], []) { TotalCount = 1 };
        Assert.Equal([1, 2, 3], await list.All().ToListAsync(Stop));
    }

    [Fact]
    public async Task Stops_when_a_route_ignores_the_page_number()
    {
        var list = new FakeList([1, 2]) { IgnoresNumber = true };
        Assert.Equal([1, 2], await list.All().ToListAsync(Stop));
        Assert.Equal(3, list.Requests.Count);
    }

    /// <summary>
    /// New items at the start of a list move the others back, by a page at most once.
    /// </summary>
    [Fact]
    public async Task Reads_on_after_one_page_that_repeats()
    {
        var list = new FakeList([1, 2], [1, 2], [3], [3], [4], []);
        Assert.Equal([1, 2, 3, 4], await list.All().ToListAsync(Stop));
    }

    [Fact]
    public async Task Reads_on_after_an_empty_page_if_the_api_counts_items_that_it_leaves_out()
    {
        var list = new FakeList([1], [], [2], []) { TotalCount = 5 };
        var options = new ListOptions { PerPage = 2 };
        Assert.Equal([1], await list.All(options).ToListAsync(Stop));
        Assert.Equal([1, 2], await list.All(options, countsMissing: true).ToListAsync(Stop));
        list.TotalCount = 4;
        Assert.Equal([1], await list.All(options, countsMissing: true).ToListAsync(Stop));
        list.TotalCount = null;
        Assert.Equal([1], await list.All(options, countsMissing: true).ToListAsync(Stop));
    }

    [Fact]
    public async Task Sends_nothing_before_the_loop_and_no_page_too_many()
    {
        var list = new FakeList([1, 2], [3], []);
        var items = list.All();
        Assert.Empty(list.Requests);
        await foreach (var item in items.WithCancellation(Stop))
        {
            Assert.Single(list.Requests);
            if (item == 2)
            {
                break;
            }
        }
        Assert.Single(list.Requests);
    }

    [Fact]
    public async Task Each_loop_starts_again()
    {
        var items = new FakeList([1], [2], []).All();
        Assert.Equal([1, 2], await items.ToListAsync(Stop));
        Assert.Equal([1, 2], await items.ToListAsync(Stop));
    }

    [Fact]
    public async Task Starts_at_a_page_and_keeps_the_size()
    {
        var list = new FakeList([1], [2], [3], []);
        var options = new ListOptions { Page = 2, PerPage = 7 };
        Assert.Equal([2, 3], await list.All(options).ToListAsync(Stop));
        Assert.Equal("?page=2&per_page=7", list.Requests[0]);
        Assert.Equal("?page=4&per_page=7", list.Requests[^1]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Cancelling_ends_the_loop_without_another_request(bool isArgument)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(Stop);
        var list = new FakeList([1, 2], [3], []);
        var items = isArgument ? list.AllUntil(cancellation.Token) : list.All();
        var read = new List<int>();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            var token = isArgument ? CancellationToken.None : cancellation.Token;
            await foreach (var item in items.WithCancellation(token))
            {
                read.Add(item);
                await cancellation.CancelAsync();
            }
        });
        Assert.Equal([1, 2], read);
        Assert.Single(list.Requests);
    }

    [Fact(Timeout = 30_000)]
    public async Task Cancelling_ends_the_request_of_a_page()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            TestContext.Current.CancellationToken
        );
        var list = new FakeList([1]) { Wait = Timeout.InfiniteTimeSpan };
        var loop = list.All().ToListAsync(cancellation.Token);
        Assert.Single(list.Requests);
        await cancellation.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await loop);
    }

    [Fact]
    public async Task A_page_that_fails_ends_the_loop()
    {
        var list = new FakeList([1], null, [2], []);
        var read = new List<int>();
        await Assert.ThrowsAsync<IOException>(async () =>
        {
            await foreach (var item in list.All().WithCancellation(Stop))
            {
                read.Add(item);
            }
        });
        Assert.Equal([1], read);
        Assert.Equal(2, list.Requests.Count);
    }

    [Theory]
    [InlineData(0, null, "options.Page")]
    [InlineData(-1, null, "options.Page")]
    [InlineData(1, 0, "options.PerPage")]
    [InlineData(1, Limit + 1, "options.PerPage")]
    public void Refuses_a_wrong_page_at_the_call(int page, int? size, string name)
    {
        var list = new FakeList();
        var options = new ListOptions { Page = page, PerPage = size };
        Assert.Throws<ArgumentOutOfRangeException>(name, () => list.All(options));
        Assert.Throws<ArgumentOutOfRangeException>(name, () =>
            PageRequest.First(ListUsers, options)
        );
        Assert.Empty(list.Requests);
    }

    [Fact]
    public void Asks_for_the_first_page_and_leaves_its_size_to_the_api()
    {
        Assert.Equal("?page=1", PageRequest.First(ListUsers, null).ToQuery().Encoded());
        var options = new ListOptions { Page = 3, PerPage = Limit };
        Assert.Equal(
            "?page=3&per_page=100",
            PageRequest.First(ListUsers, options).ToQuery().Encoded()
        );
    }

    [Fact]
    public void Sends_the_filters_with_every_page()
    {
        var options = new Filters
        {
            Tenant = "a&b",
            Roles = ["admin", "editor"],
            Page = 2,
        };
        var first = PageRequest.First(ListUsers, options);
        const string Sent = "?tenant=a%26b&role=admin&role=editor";
        Assert.Equal(Sent + "&page=2", first.ToQuery().Encoded());
        Assert.Equal(Sent + "&page=3", (first with { Number = 3 }).ToQuery().Encoded());
        Assert.Equal("?page=1", PageRequest.First(ListUsers, new Filters()).ToQuery().Encoded());
    }

    [Fact]
    public void A_list_that_changes_after_the_call_changes_no_filter()
    {
        var roles = new List<string> { "admin" };
        var first = PageRequest.First(ListUsers, new Filters { Roles = roles });
        roles.Add("editor");
        Assert.Equal("?role=admin&page=1", first.ToQuery().Encoded());
    }

    /// <summary>The API can take a blank filter for none, and return every item.</summary>
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\t")]
    public void Refuses_a_blank_filter(string value)
    {
        var error = Assert.Throws<ArgumentException>(() =>
            PageRequest.First(ListUsers, new Filters { Tenant = value })
        );
        Assert.Equal(
            "The filter tenant is blank, and the API could return every item for it."
                + " Set it to null to read every item."
                + " If nothing may be listed, do not make the call.",
            error.Message
        );
        var oneOfTwo = Assert.Throws<ArgumentException>(() =>
            PageRequest.First(ListUsers, new Filters { Roles = ["admin", value] })
        );
        Assert.StartsWith(
            "The filter role has a blank value, and the API could return every item for it.",
            oneOfTwo.Message,
            StringComparison.Ordinal
        );
    }

    [Fact]
    public void Refuses_a_filter_without_values()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            PageRequest.First(ListUsers, new Filters { Roles = [] })
        );
        Assert.Equal(
            "The filter role has no values, and the API could return every item for it."
                + " Set it to null to read every item."
                + " If nothing may be listed, do not make the call.",
            error.Message
        );
    }

    [Fact]
    public void A_page_shows_its_counts_and_not_its_items()
    {
        var page = new Page<string>
        {
            Items = ["canary"],
            Number = 2,
            TotalCount = 1001,
        };
        Assert.Equal("Page 2 with 1 items of 1001", page.ToString());
        Assert.Equal("Page 1 with 0 items", new Page<string>().ToString());
    }

    private sealed record Filters : ListOptions
    {
        public string? Tenant { get; init; }

        public IReadOnlyCollection<string>? Roles { get; init; }

        internal override void AddFilters(Query query) =>
            query.AddFilter("tenant", Tenant).AddFilter("role", Roles);
    }

    /// <summary>A list whose pages are given. The page null stands for a failed request.</summary>
    private sealed class FakeList(params int[]?[] pages)
    {
        public List<string> Requests { get; } = [];

        public long? TotalCount { get; set; }

        public bool IgnoresNumber { get; init; }

        public TimeSpan Wait { get; init; } = TimeSpan.Zero;

        public IAsyncEnumerable<int> All(ListOptions? options = null, bool countsMissing = false) =>
            Pages.ReadAll(PageRequest.First(ListUsers, options), ReadAsync, countsMissing);

        public IAsyncEnumerable<int> AllUntil(CancellationToken stop) =>
            Pages.ReadAll(PageRequest.First(ListUsers, null), ReadAsync, cancellationToken: stop);

        private async Task<PageReply<int>> ReadAsync(PageRequest request, CancellationToken stop)
        {
            Requests.Add(request.ToQuery().Encoded());
            await Task.Delay(Wait, stop);
            var items = pages[IgnoresNumber ? 0 : request.Number - 1]
                ?? throw new IOException("failed");
            var page = new Page<int>
            {
                Items = items,
                Number = request.Number,
                TotalCount = TotalCount,
            };
            return new PageReply<int>(page, JsonSerializer.SerializeToUtf8Bytes(items));
        }
    }
}
