using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace bulkdial
{
    /// <summary>What a call says: either TwiML sent with the call, or the address Twilio gets it from.</summary>
    internal sealed class Message
    {
        // Twilio's limit for TwiML sent with a call.
        private const int MaxTwimlLength = 4000;

        public Message(Uri url)
        {
            Url = url;
        }

        private Message(string twiml)
        {
            Twiml = CheckTwiml(twiml);
        }

        public string Twiml { get; }
        public Uri Url { get; }

        /// <summary>Reads a setting that holds text to speak, TwiML or an https address, as a string or a list of strings.</summary>
        /// <exception cref="FormatException">The setting can't be used. The message follows the setting's name.</exception>
        public static Message Parse(JsonElement value)
        {
            List<string> lines = ReadLines(value);
            if (lines.Count == 0)
            {
                throw new FormatException("is empty");
            }

            if (lines[0].StartsWith('<'))
            {
                return new Message(string.Join("\n", lines));
            }

            if (lines.Count == 1 && IsWebAddress(lines[0]))
            {
                return new Message(ParseUrl(lines[0]));
            }

            var response = new XElement("Response", lines.Select(line => new XElement("Say", line)));
            return new Message(response.ToString(SaveOptions.DisableFormatting));
        }

        public static Uri ParseUrl(string value)
        {
            if (!Uri.TryCreate(value, UriKind.Absolute, out Uri url) || url.Scheme != Uri.UriSchemeHttps)
            {
                throw new FormatException("should be a full address starting with https://");
            }

            return url;
        }

        private static bool IsWebAddress(string value)
        {
            return value.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("http://", StringComparison.OrdinalIgnoreCase);
        }

        private static List<string> ReadLines(JsonElement value)
        {
            JsonElement[] items = value.ValueKind == JsonValueKind.Array ? value.EnumerateArray().ToArray() : new[] { value };
            if (items.Any(item => item.ValueKind != JsonValueKind.String))
            {
                throw new FormatException("should be text in double quotes, or a list of them in square brackets");
            }

            return items.Select(item => item.GetString().Trim()).Where(line => line.Length > 0).ToList();
        }

        private static string CheckTwiml(string twiml)
        {
            try
            {
                if (XDocument.Parse(twiml).Root.Name != "Response")
                {
                    throw new FormatException("should start with <Response> and end with </Response>");
                }
            }
            catch (XmlException ex)
            {
                throw new FormatException($"is not valid TwiML: {ex.Message}");
            }

            if (twiml.Length > MaxTwimlLength)
            {
                throw new FormatException($"is too long. Twilio allows {MaxTwimlLength} characters of TwiML, and this makes {twiml.Length}");
            }

            return twiml;
        }
    }
}
