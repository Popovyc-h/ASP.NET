using System.ComponentModel.DataAnnotations;

namespace CodeVerifier.Delivery;

public class ViberOptions
{
    [Required, Url] public string BaseUrl { get; set; } = "";
    [Required] public string Token { get; set; } = "";
    [Required] public string ViberSender { get; set; } = "";
    [Required] public string SmsSender { get; set; } = "";
}
