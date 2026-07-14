namespace DogBreeding.Application.DTOs;

public class LitterDto
{
    public Guid Id { get; set; }
    public Guid BreederId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}