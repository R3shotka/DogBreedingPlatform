using DogBreeding.Domain.Enums;

namespace DogBreeding.Application.DTOs;

public class LitterListQuery
{
    public LitterStatus? Status { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 10;

    public (int PageNumber, int PageSize) GetSafePagination()
    {
        var safePageNumber = PageNumber < 1 ? 1 : PageNumber;
        var safePageSize = PageSize switch
        {
            < 1 => 10,
            > 100 => 100,
            _ => PageSize
        };
        return (safePageNumber, safePageSize);
    }
}