namespace Petifor.Models.Entities
{
    public class Customer : ApplicationUser
    {   
        public required string Name { get; set; }
        public List<Pet> Pets { get; set; } = [];

    }
}
