using System;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Twilio;
using Twilio.Exceptions;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace bulkdial
{
    internal static class Program
    {
        public const string NumberFormat = "in international format with no spaces, such as +441632960001";

        private const int MaxCalls = 100;
        private static readonly string[] HelpOptions = { "-h", "--help", "/?", "help" };

        private static int Main(string[] args)
        {
            Console.WriteLine("Twilio Bulk Dialler v{0} by Jamie Laundon", Assembly.GetExecutingAssembly().GetName().Version.ToString(3));
            Console.WriteLine();

            int exitCode = Run(args);

            // ReadKey throws when there is no console, e.g. in a script.
            if (!Console.IsInputRedirected)
            {
                Console.WriteLine();
                Console.WriteLine("Press any key to exit");
                Console.ReadKey();
            }

            return exitCode;
        }

        private static int Run(string[] args)
        {
            if (args.Length == 0 || HelpOptions.Contains(args[0], StringComparer.OrdinalIgnoreCase))
            {
                ShowHelp();
                return 0;
            }

            if (args.Length < 2 || args.Length > 3)
            {
                ShowError(args.Length < 2
                    ? "The number of calls is missing."
                    : "Too many arguments. Write the phone number and the message name without spaces.");
                Console.WriteLine();
                ShowHelp();
                return 1;
            }

            try
            {
                string toNumber = ParseNumber(args[0]);
                int count = ParseCallCount(args[1]);
                Dial(Settings.Load(), toNumber, count, args.Length == 3 ? args[2] : null);
                return 0;
            }
            catch (UserException ex)
            {
                ShowError(ex.Message);
            }
            catch (Exception ex)
            {
                ShowError($"Something unexpected went wrong ({ex.GetType().Name}): {ex.Message}");
            }

            return 1;
        }

        private static void ShowError(string message)
        {
            Console.Error.WriteLine("Error: {0}", message);
        }

        private static void ShowHelp()
        {
            Console.WriteLine("Calls one number several times, to test phone systems.");
            Console.WriteLine("Every call spends money from your Twilio account.");
            Console.WriteLine();
            Console.WriteLine("Usage:    bulkdial <number> <number of calls> [message]");
            Console.WriteLine("Example:  bulkdial +441632960001 5");
            Console.WriteLine();
            Console.WriteLine("  <number>           {0}", NumberFormat);
            Console.WriteLine("  <number of calls>  from 1 to {0}", MaxCalls);
            Console.WriteLine("  [message]          name of a message in your settings; leave it out for the default");
            Console.WriteLine();
            Console.WriteLine("Settings: {0}", Settings.FilePath);
            Console.WriteLine("          To create it, copy {0} and fill in your Twilio details.", Settings.ExampleFileName);

            try
            {
                Console.WriteLine("Messages: {0}", Settings.Load().DescribeMessages());
            }
            catch (Exception)
            {
                // Help still has to work before the settings are filled in.
            }
        }

        public static bool IsInternationalNumber(string value)
        {
            return Regex.IsMatch(value, @"\A\+[1-9][0-9]{6,14}\z");
        }

        private static string ParseNumber(string value)
        {
            // Twilio can also call SIP addresses and its own client apps.
            bool isAddress = value.StartsWith("sip:", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("client:", StringComparison.OrdinalIgnoreCase);
            if (!isAddress && !IsInternationalNumber(value))
            {
                throw new UserException($"\"{value}\" is not a valid number to call. It should be {NumberFormat}.");
            }

            return value;
        }

        private static int ParseCallCount(string value)
        {
            if (!int.TryParse(value, out int count) || count < 1)
            {
                throw new UserException($"\"{value}\" is not a valid number of calls. It should be a whole number from 1 to {MaxCalls}.");
            }

            if (count > MaxCalls)
            {
                Console.WriteLine("Maximum number of calls is {0}", MaxCalls);
                return MaxCalls;
            }

            return count;
        }

        private static void Dial(Settings settings, string toNumber, int count, string messageName)
        {
            Message message = settings.GetMessage(messageName);
            Console.WriteLine("Number to dial: {0}", toNumber);
            Console.WriteLine("Number of calls: {0}", count);
            Console.WriteLine("Message: {0}", messageName ?? (string.IsNullOrWhiteSpace(settings.DefaultMessage) ? settings.TwimlUrl : $"{settings.DefaultMessage} (default)"));
            Console.WriteLine();

            TwilioClient.Init(settings.ApiKeySid, settings.ApiKeyClientSecret, settings.AccountSid);

            var to = new PhoneNumber(toNumber);
            var from = new PhoneNumber(settings.FromNumber);
            Twiml twiml = message.Twiml == null ? null : new Twiml(message.Twiml);

            for (int i = 0; i < count; i++)
            {
                try
                {
                    CallResource call = CallResource.Create(to, from, url: message.Url, twiml: twiml);
                    Console.WriteLine("{0} {1} {2}", DateTime.Now.ToLongTimeString(), call.ToFormatted, call.Sid);
                }
                catch (TwilioException ex)
                {
                    throw new UserException($"Call {i + 1} of {count} failed, so no more were made. {Explain(ex)}");
                }
            }

            Console.WriteLine();
            Console.WriteLine("Done. Calls started: {0}", count);
        }

        private static string Explain(TwilioException exception)
        {
            switch (exception)
            {
                case ApiException api when api.Status == 401:
                    return $"Twilio did not accept your login. Check accountSid, apiKeySid and apiKeyClientSecret in {Settings.FileName}.{Environment.NewLine}"
                        + Details(api);
                case ApiException api when api.Status >= 500 || api.Code == 0:
                    return $"Twilio is having problems at its end. Try again in a few minutes.{Environment.NewLine}"
                        + "That call may still have gone through, so check the Twilio call log first.";
                case ApiException api:
                    return $"Twilio refused it.{Environment.NewLine}" + Details(api);
                case ApiConnectionException connection:
                    // The request may have arrived even though the reply did not.
                    return $"There was no usable reply from Twilio. Check your internet connection.{Environment.NewLine}"
                        + $"That call may still have gone through, so check the Twilio call log before trying again.{Environment.NewLine}"
                        + $"Details: {connection.GetBaseException().Message}";
                default:
                    return exception.Message;
            }
        }

        private static string Details(ApiException exception)
        {
            string details = $"Twilio says: {exception.Message} (error {exception.Code})";
            return string.IsNullOrEmpty(exception.MoreInfo) ? details : $"{details}{Environment.NewLine}More help: {exception.MoreInfo}";
        }
    }
}
