using Xunit;

namespace Doctorly.Tests.IntegrationTests
{
    [CollectionDefinition("Integration Tests")]
    public class TestCollection : ICollectionFixture<TestWebApplicationFactory>
    {
    }
}
