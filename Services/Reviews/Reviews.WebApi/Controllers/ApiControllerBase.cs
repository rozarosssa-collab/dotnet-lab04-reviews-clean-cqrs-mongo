using AutoMapper;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace Reviews.WebApi.Controllers;

/// <summary>Контролери не знають ні про репозиторії, ні про MongoDB: лише ISender і AutoMapper.</summary>
[ApiController]
public abstract class ApiControllerBase(ISender sender, IMapper mapper) : ControllerBase
{
    protected ISender Sender => sender;
    protected IMapper Mapper => mapper;
}
