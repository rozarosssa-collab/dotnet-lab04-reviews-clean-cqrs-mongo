using AutoMapper;
using Catalog.Bll.Mapping;
using Microsoft.Extensions.Logging.Abstractions;

namespace Catalog.Tests;

public class MappingTests
{
    [Fact]
    public void CatalogProfile_ConfigurationIsValid()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<CatalogProfile>(), NullLoggerFactory.Instance);

        config.AssertConfigurationIsValid();
    }
}
