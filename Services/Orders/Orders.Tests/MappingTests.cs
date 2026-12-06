using AutoMapper;
using Microsoft.Extensions.Logging.Abstractions;
using Orders.Bll.Mapping;

namespace Orders.Tests;

public class MappingTests
{
    [Fact]
    public void OrderProfile_ConfigurationIsValid()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<OrderProfile>(), NullLoggerFactory.Instance);

        config.AssertConfigurationIsValid();
    }
}
