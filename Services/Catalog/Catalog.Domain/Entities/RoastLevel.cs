namespace Catalog.Domain.Entities;

/// <summary>Ступінь обсмаження. У БД зберігається рядком: '', 'light', 'medium', 'dark'.</summary>
public enum RoastLevel
{
    None = 0,
    Light = 1,
    Medium = 2,
    Dark = 3
}
