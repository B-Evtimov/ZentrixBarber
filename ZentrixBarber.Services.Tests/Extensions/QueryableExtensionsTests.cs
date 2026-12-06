using ZentrixBarber.Data;
using ZentrixBarber.Services.Extensions;
using ZentrixBarber.Services.Tests.Common;
using ZentrixBarber.Web.ViewModels.Common;

namespace ZentrixBarber.Services.Tests.Extensions
{
    [TestFixture]
    public class QueryableExtensionsTests
    {
        private ApplicationDbContext dbContext = null!;

        [SetUp]
        public void SetUp()
        {
            dbContext = TestDbContextFactory.Create();
        }

        [TearDown]
        public void TearDown()
        {
            dbContext.Dispose();
        }

        [Test]
        public async Task ToPaginatedListAsync_ReturnsRequestedPage()
        {
            PaginatedList<int> result = await dbContext.Treatments
                .OrderBy(t => t.Id)
                .Select(t => t.Id)
                .ToPaginatedListAsync(2, 4);

            Assert.That(result, Is.EqualTo(new[] { 5, 6 }));
            Assert.That(result.PageIndex, Is.EqualTo(2));
            Assert.That(result.TotalPages, Is.EqualTo(2));
        }

        [TestCase(0, 1)]
        [TestCase(-5, 1)]
        [TestCase(99, 2)]
        public async Task ToPaginatedListAsync_ClampsInvalidPageNumbers(int requestedPage, int expectedPage)
        {
            PaginatedList<int> result = await dbContext.Treatments
                .OrderBy(t => t.Id)
                .Select(t => t.Id)
                .ToPaginatedListAsync(requestedPage, 4);

            Assert.That(result.PageIndex, Is.EqualTo(expectedPage));
            Assert.That(result.Any(), Is.True);
        }

        [Test]
        public async Task ToPaginatedListAsync_ForEmptyQuery_ReturnsFirstEmptyPage()
        {
            PaginatedList<int> result = await dbContext.Treatments
                .Where(t => t.Id > 100)
                .Select(t => t.Id)
                .ToPaginatedListAsync(3, 4);

            Assert.That(result, Is.Empty);
            Assert.That(result.PageIndex, Is.EqualTo(1));
            Assert.That(result.HasNextPage, Is.False);
        }
    }
}
