using System.ComponentModel.DataAnnotations;

namespace GestionInventario.Models
{
    public class UsuarioRol
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UsuarioId { get; set; }

        [Required]
        public string RolId { get; set; }

        public string RolNombre { get; set; }
    }
}