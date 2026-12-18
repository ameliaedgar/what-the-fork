using System.Web;
using WhatTheForkMVC.Classes;
using WhatTheForkMVC.Classes.Emails;
namespace WhatTheForkMVC.Classes.Emails
{
    public class VerificationEmail
    {
        private readonly String fromEmail;

        public VerificationEmail()
        {
            IConfiguration config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true)
                .AddEnvironmentVariables()
                .Build();

            fromEmail = config["Email:FromAddress"] ?? "";
        }

        public bool SendVerificationEmail(String email, String firstname, String link)
        {
            String subject= "WhatTheFork Account Verification";
            String body =
                        "<p>Hello "+HttpUtility.HtmlEncode(firstname) + ",</p>" +
                        "<p> Thank you for registering with WhatTheFork! Please click the link below to verify your account:</p>"+
                        "<p><a href=\"" + HttpUtility.HtmlEncode(link) + "\">Verify Account</a></p>" +
                        "<p>If you did not register for an account, please ignore this email.</p>";
            try
            {
              Email objEmail = new Email();
                objEmail.SendMail(email, fromEmail, subject, body);
                return true;
            }
            catch (Exception ex)
            {
                return false;
            }
            
        }
    }
}
