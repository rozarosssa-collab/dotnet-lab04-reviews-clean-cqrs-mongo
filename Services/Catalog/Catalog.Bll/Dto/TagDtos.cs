using System.ComponentModel.DataAnnotations;

namespace Catalog.Bll.Dto;

public class CreateTagDto
{
    [Required, StringLength(50)]
    public string Name { get; set; } = "";
}

public record TagDto(int Id, string Name);
