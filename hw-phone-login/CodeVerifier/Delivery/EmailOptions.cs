using System.ComponentModel.DataAnnotations;

namespace CodeVerifier.Delivery;

public class EmailOptions
{
    [Required] public string Host { get; set; } = "";
    [Required, Range(1, 65535)] public int Port { get; set; } = 1025;
    [Required] public string Security { get; set; } = "";
    [Required] public string FromAddress { get; set; } = "";
    [Required] public string FromName { get; set; } = "";
}
