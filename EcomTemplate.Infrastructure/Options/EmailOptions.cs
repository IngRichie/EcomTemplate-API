namespace EcomTemplate.Infrastructure.Options;

public class EmailOptions
{
    public string FromName { get; set; } = "EcomTemplate";
    public string FromEmail { get; set; } = "no-reply@ecomtemplate.local";
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public string SmtpUsername { get; set; } = string.Empty;
    public string SmtpPassword { get; set; } = string.Empty;
    public bool EnableSsl { get; set; } = true;
    public string FrontendBaseUrl { get; set; } = "http://localhost:3000";
}
