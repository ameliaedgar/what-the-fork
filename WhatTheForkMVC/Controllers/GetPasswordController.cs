using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages.Infrastructure;
using System.Data;
using WhatTheForkMVC.Classes;
using WhatTheForkMVC.Classes.Login;

namespace WhatTheForkMVC.Controllers
{
    public class GetPasswordController : Controller
    {

        AccountDB objAccountDB = new AccountDB();
        // UserAccounts objUser;
        SecurityQuestionChecks objQuestionCheck = new SecurityQuestionChecks();
        public IActionResult getEmail(string email)
        {


            return View();
        }
        public IActionResult Submit(string answer, string email)
        {
            UserAccounts objUser;

            try { objUser = objAccountDB.GetUserByEmail(email); }
            catch (Exception ex)
            {
                ViewData["EmailMsg"] = "Something went wrong. Please try again";
                return View();
            }

            if (objUser == null)
            {
                ViewData["EmailMsg"] = "If an account exists for that email, a recovery question will be shown.";
                return View();
            }

            DataRow dr = objQuestionCheck.SelectRandomnSecurityQuestion(objUser.UserID);
            if (dr == null)
            {
                ViewData["Message"] = "No security questions are set up for this account.";
                return View();
            }

            int selectedQ = Convert.ToInt32(dr["QuestionID"]);
            Boolean answerCheck = objQuestionCheck.CheckAnswer(objUser.UserID, selectedQ, answer);

            if (answerCheck)
            {
                ViewData["Message"] = "Identity verified. Passwords are stored as one-way hashes and cannot be displayed; please use a password reset once configured.";
            }
            else
            {
                ViewData["Message"] = "That answer did not match our records. Please try again.";
            }

            return View();
        }
        public IActionResult NewQuestion(string email)
        {
            UserAccounts objUser = objAccountDB.GetUserByEmail(email);
            if (objUser == null)
            {
                ViewData["EmailMsg"] = "If an account exists for that email, a recovery question will be shown.";
                return View();
            }

            DataRow dr = objQuestionCheck.SelectRandomnSecurityQuestion(objUser.UserID);
            if (dr != null)
            {
                ViewData["Message"] = dr;
            }
            else
            {
                ViewData["Message"] = "No security questions are set up for this account.";
            }
            return View();
        }


    }
}
