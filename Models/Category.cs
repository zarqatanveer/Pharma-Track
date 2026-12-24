using System.ComponentModel.DataAnnotations;

namespace Pharma_Track.Models
{
    public class Category
    {
        public int Id { get; set; }

        [StringLength(50)]
        [Required(ErrorMessage="Category name is required")]
        public String Name { get; set; }= string.Empty;
    }
}



  

   
 
