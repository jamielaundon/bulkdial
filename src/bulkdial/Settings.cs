using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace bulkdial
{
    /// <summary>Settings read from bulkdial.json, next to the program.</summary>
    internal sealed class Settings
    {
        public const string FileName = "bulkdial.json";
        public const string ExampleFileName = "bulkdial.example.json";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        public static string FilePath => Path.Combine(AppContext.BaseDirectory, FileName);

        public string AccountSid { get; set; }
        public string ApiKeySid { get; set; }
        public string ApiKeyClientSecret { get; set; }
        public string FromNumber { get; set; }

        /// <summary>The message to use when none is named on the command line.</summary>
        public string DefaultMessage { get; set; }
        public Dictionary<string, JsonElement> Messages { get; set; }

        /// <summary>Used only when there is no default message.</summary>
        public string TwimlUrl { get; set; }

        [JsonExtensionData]
        public Dictionary<string, JsonElement> Unknown { get; set; }

        public static Settings Load()
        {
            Settings settings = Read();
            List<string> problems = settings.FindProblems().ToList();
            if (problems.Count > 0)
            {
                throw new UserException($"Please fix these settings in {FilePath}:"
                    + string.Concat(problems.Select(p => $"{Environment.NewLine}  - {p}")));
            }

            return settings;
        }

        /// <summary>Finds a message by name, or the default if the name is null.</summary>
        public Message GetMessage(string name)
        {
            if (name == null && string.IsNullOrWhiteSpace(DefaultMessage))
            {
                return new Message(Message.ParseUrl(TwimlUrl));
            }

            string key = FindMessageName(name ?? DefaultMessage);
            if (key == null)
            {
                throw new UserException($"There is no message called \"{name}\" in {FileName}. "
                    + (HasMessages ? $"Choose from: {DescribeMessages()}" : "It has no messages yet."));
            }

            return Message.Parse(Messages[key]);
        }

        public string DescribeMessages()
        {
            if (!HasMessages)
            {
                return "none";
            }

            string defaultName = FindMessageName(DefaultMessage);
            return string.Join(", ", Messages.Keys.Select(name => name == defaultName ? $"{name} (default)" : name));
        }

        private bool HasMessages => Messages?.Count > 0;

        private string FindMessageName(string name)
        {
            return Messages?.Keys.FirstOrDefault(key => key.Equals(name, StringComparison.OrdinalIgnoreCase));
        }

        private static Settings Read()
        {
            string json;
            try
            {
                json = File.ReadAllText(FilePath);
            }
            catch (FileNotFoundException)
            {
                throw new UserException($"There is no settings file at {FilePath}{Environment.NewLine}"
                    + $"Copy {ExampleFileName} to {FileName} in that folder and fill in your Twilio details.");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new UserException($"The settings file could not be opened: {ex.Message}");
            }

            if (string.IsNullOrWhiteSpace(json))
            {
                throw new UserException($"The settings file is empty: {FilePath}{Environment.NewLine}"
                    + $"Copy the contents of {ExampleFileName} into it and fill in your Twilio details.");
            }

            try
            {
                return JsonSerializer.Deserialize<Settings>(json, JsonOptions) ?? new Settings();
            }
            catch (JsonException ex)
            {
                throw new UserException($"The settings file has a mistake on or just before line {ex.LineNumber + 1}: {FilePath}{Environment.NewLine}"
                    + "Check that every name and value is in double quotes, with a comma between settings.");
            }
        }

        private IEnumerable<string> FindProblems()
        {
            foreach (string name in Unknown?.Keys ?? Enumerable.Empty<string>())
            {
                yield return $"\"{name}\" is not a setting. Use accountSid, apiKeySid, apiKeyClientSecret, fromNumber, defaultMessage and messages";
            }

            if (string.IsNullOrWhiteSpace(AccountSid))
            {
                yield return "accountSid is missing";
            }
            else if (!Regex.IsMatch(AccountSid, @"\AAC[0-9a-fA-F]{32}\z"))
            {
                yield return "accountSid should be AC followed by 32 letters and digits, as shown in the Twilio console";
            }

            if (string.IsNullOrWhiteSpace(ApiKeySid))
            {
                yield return "apiKeySid is missing";
            }
            else if (!Regex.IsMatch(ApiKeySid, @"\ASK[0-9a-fA-F]{32}\z"))
            {
                yield return "apiKeySid should be SK followed by 32 letters and digits, as shown in the Twilio console";
            }

            if (string.IsNullOrWhiteSpace(ApiKeyClientSecret))
            {
                yield return "apiKeyClientSecret is missing. Twilio shows it only once, so create a new key if you don't have it";
            }

            if (string.IsNullOrWhiteSpace(FromNumber))
            {
                yield return "fromNumber is missing";
            }
            else if (!Program.IsInternationalNumber(FromNumber))
            {
                yield return $"fromNumber \"{FromNumber}\" should be {Program.NumberFormat}";
            }

            foreach (string name in Messages?.Keys ?? Enumerable.Empty<string>())
            {
                string problem = FindProblem(() => Message.Parse(Messages[name]));
                if (problem != null)
                {
                    yield return $"message \"{name}\" {problem}";
                }
            }

            if (!string.IsNullOrWhiteSpace(DefaultMessage))
            {
                if (FindMessageName(DefaultMessage) == null)
                {
                    yield return $"defaultMessage is \"{DefaultMessage}\", but there is no message with that name";
                }
            }
            else if (string.IsNullOrWhiteSpace(TwimlUrl))
            {
                yield return "defaultMessage is missing. It should be the name of one of your messages";
            }
            else
            {
                string problem = FindProblem(() => Message.ParseUrl(TwimlUrl));
                if (problem != null)
                {
                    yield return $"twimlUrl {problem}";
                }
            }
        }

        private static string FindProblem(Action parse)
        {
            try
            {
                parse();
                return null;
            }
            catch (FormatException ex)
            {
                return ex.Message;
            }
        }
    }
}
