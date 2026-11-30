namespace Petifor.Models.Entities
{
    public class Customer : ApplicationUser
    {   
        public List<Pet> Pets { get; set; } = [];

    }
}
