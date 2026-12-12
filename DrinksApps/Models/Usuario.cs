using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DrinksApps.Models
{
    [Table("Usuarios")]
    public class Usuario
    {
        [Key]
        public int Id { get; set; }

        // NOME
        [Required(ErrorMessage = "O nome é obrigatório.")]
        [StringLength(80, MinimumLength = 3,
            ErrorMessage = "O nome deve ter entre 3 e 80 caracteres.")]
        public string Nome { get; set; } = string.Empty;

        // EMAIL
        [Required(ErrorMessage = "O e-mail é obrigatório.")]
        [EmailAddress(ErrorMessage = "Informe um e-mail válido.")]
        public string Email { get; set; } = string.Empty;

        // TELEFONE
        [Required(ErrorMessage = "O telefone é obrigatório.")]
        [StringLength(15, MinimumLength = 10,
            ErrorMessage = "O telefone deve ter entre 10 e 15 dígitos.")]
        [RegularExpression(@"^\d+$",
            ErrorMessage = "O telefone deve conter apenas números.")]
        public string Telefone { get; set; } = string.Empty;

        // SENHA
        [Required(ErrorMessage = "A senha é obrigatória.")]
        [StringLength(20, MinimumLength = 6,
            ErrorMessage = "A senha deve ter entre 6 e 20 caracteres.")]
        [DataType(DataType.Password)]
        public string Senha { get; set; } = string.Empty;

        // CONFIRMAÇÃO DE SENHA (SOMENTE PARA O FORMULÁRIO)
        [NotMapped]
        [Required(ErrorMessage = "Confirme a senha.")]
        [DataType(DataType.Password)]
        [Compare("Senha", ErrorMessage = "As senhas não conferem.")]
        public string ConfirmarSenha { get; set; } = string.Empty;

        // PERFIL
        [Required]
        [StringLength(20)]
        public string Perfil { get; set; } = "Cliente";

        // STATUS
        public bool Ativo { get; set; } = true;

        // PUSH (token de notificação do celular)
        public string? PushToken { get; set; }
    }
}