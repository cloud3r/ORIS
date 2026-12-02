using System.Net;
using System.Net.Mail;
using CustomHttpServer.Framework.Attributes;
using CustomHttpServer.Framework.Configuration;
using CustomHttpServer.Framework.Helpers;
using CustomHttpServer.Framework.Results;

namespace CustomHttpServer.Controllers;

[Controller("home-work")]
public class HomeWorkController : BaseController
{
    private const string GroupNumber = "11-507";
    private const string FullName = "Багаутдинов Дамир Риядович";

    [Get("send")]
    public IHttpResult Send(string to)
    {
        if (string.IsNullOrWhiteSpace(to))
            return Text("Не указан адрес получателя.", HttpStatusCode.BadRequest);

        try
        {
            var recipient = new MailAddress(to);
            var smtp = SmtpSettings.Load();

            using var zip = ProjectArchiver.BuildProjectZip();

            using var message = new MailMessage(
                new MailAddress(smtp.User),
                recipient)
            {
                Subject = $"Домашняя работа: {FullName}, группа {GroupNumber}",
                Body = $"Группа: {GroupNumber}\nФИО: {FullName}"
            };

            message.Attachments.Add(
                new Attachment(zip, "project.zip", "application/zip"));

            using var client = new SmtpClient(smtp.Host, smtp.Port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(smtp.User, smtp.Pass)
            };

            client.Send(message);

            return Text("Письмо успешно отправлено!");
        }
        catch (FormatException)
        {
            return Text("Некорректный адрес электронной почты.",
                HttpStatusCode.BadRequest);
        }
    }
}