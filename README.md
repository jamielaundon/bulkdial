# bulkdial

A small Windows program that rings one phone number up to 100 times, using your
[Twilio](https://www.twilio.com) account. Once the voice call is answered, it reads a message defined in the config file. It was made for testing phone systems with real calls, and to see behaviour when ISDN30 or SIP trunks are busy.

> **Every call costs money from your Twilio account.** Only ring numbers you have
> permission to test.

## Before you start

You need:

- a 64-bit Windows PC
- a Twilio account with a phone number that can make calls

You don't need to install anything else. A Twilio account will need to be loaded with credit, typically $20 to start with. You may get best results if you set up a valid outgoing caller ID so that test calls are easily identified from real calls.

## Set it up

1. Download the zip file from the
   [latest release](https://github.com/jamielaundon/bulkdial/releases/latest) and
   extract it to a folder.
2. In that folder, make a copy of `bulkdial.example.json` and name the copy
   `bulkdial.json`.
3. Open `bulkdial.json` in Notepad and put your details between the quotes:

   ```json
   {
     "accountSid": "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
     "apiKeySid": "SKxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx",
     "apiKeyClientSecret": "your client secret",
     "fromNumber": "+441632960001",
     "defaultMessage": "test",
     "messages": {
       "test": "This is a test call. Goodbye."
     }
   }
   ```

| Setting | What it is | Where to find it |
| --- | --- | --- |
| `accountSid` | Your account's ID, starting with `AC` | Twilio console |
| `apiKeySid` | The ID of an API key, starting with `SK` | **SID**, when you create an API key in the Twilio console |
| `apiKeyClientSecret` | The password for that API key | **Client secret**, shown only once, when you create the key |
| `fromNumber` | The Twilio number the calls come from | Your phone numbers in the Twilio console |
| `messages` | The messages a call can say, each with a name you choose | See [Choose what the call says](#choose-what-the-call-says) |
| `defaultMessage` | The name of the message to use when you don't pick one | One of the names in `messages` |

Use a separate API key just for this program, so you can cancel it without
affecting anything else. If Twilio offers you a restricted key, it only needs
permission to make calls.

**Keep `bulkdial.json` private.** Anyone who has it can spend money on your Twilio
account. Delete it before you share the folder.

### Choose what the call says

Put as many messages as you like in `messages`. Each can be written in one of these
ways:

```json
"defaultMessage": "test",
"messages": {
  "test": "This is a test call. Goodbye.",
  "long": [
    "Hello, this is a test number used to test a phone system. Please ignore this call.",
    "Goodbye."
  ],
  "british": "<Response><Say language='en-GB'>This is a test call.</Say></Response>",
  "online": "https://handler.twilio.com/twiml/..."
}
```

- **Plain text** (`test`) is read out by Twilio. This is all most messages need.
- **A list** (`long`) is read out one line after another.
- **TwiML** (`british`) is Twilio's language for calls. Use it to change the voice,
  add pauses or play a recording. See
  [Twilio's TwiML documentation](https://www.twilio.com/docs/voice/twiml) for
  everything it can do. Write `'` instead of `"` inside it, because `"`
  ends the text in a JSON file. Long TwiML can be split into a list of lines.
- **A web address** (`online`) tells Twilio to fetch the TwiML from there, such as
  from a TwiML Bin in the Twilio console. It must start with `https://`.

Settings files from before version 1.1 that have `twimlUrl` instead still work.

## Make some calls

Open Command Prompt or PowerShell in the folder. Type the number to ring, then how
many calls to make. This makes 5 calls:

```
.\bulkdial +441632960001 5
```

That uses your default message. To use another, add its name:

```
.\bulkdial +441632960001 5 british
```

Write the number with its country code and no spaces: `+441632960001`, not
`01632 960001`.

Twilio is asked to start the calls one after another, without waiting for each to
finish, so several can be ringing at once. You see a line for each call as it
starts.

To see the help and a list of your messages, run `.\bulkdial` on its own.

## If something goes wrong

The program tells you what the problem is and stops at the first call that fails.

| Message | What to do |
| --- | --- |
| There is no settings file | Do step 2 above. Check that the file isn't really named `bulkdial.json.txt`. |
| The settings file has a mistake | Look at the line it mentions for a missing quote or comma. |
| Please fix these settings | Correct each setting it lists. |
| There is no message called ... | Use one of the names it lists, or add the message to `bulkdial.json`. |
| Twilio did not accept your login | Check `accountSid` and `apiKeySid` against the Twilio console. If you no longer have the client secret, create a new key. |
| Twilio refused it | Read Twilio's reason, and follow the link if there is one. |
| There was no usable reply from Twilio | Check your internet connection. Check the Twilio call log before trying again, because the call may have gone through. |

## For developers

The code is in `src/bulkdial` and uses .NET 10.

**Build on GitHub.** Every push is built automatically. To start a build yourself,
go to **Actions > Build > Run workflow**. When it finishes, download
`bulkdial-win-x64` from the bottom of the run's page.

**Publish a release.**

Add the new version to the [version history](#version-history) and merge it to
`main`. Then:

1. Open [Draft a new release](https://github.com/jamielaundon/bulkdial/releases/new).
2. Under the tag menu, type a new version such as `v1.2.0` and choose to create it
   on publish.
3. Click **Publish release**.

The zip is added to the release a few minutes later, once the build passes. The tag
must start with `v`, and it sets the program's version number. Pushing a version tag
with git does the same thing, and creates the release for you.

**Build on your own computer.** Install the
[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then run this
from the top folder of the project. The program ends up in `publish`.

```
dotnet publish src/bulkdial/bulkdial.csproj -c Release -r win-x64 --self-contained -o publish
```

You can keep a `bulkdial.json` in `src/bulkdial` and the build will copy it for
you. Git ignores that file. Never put real details in `bulkdial.example.json`.

**In scripts,** the exit code is 0 if every call started and 1 if anything failed.

## Version history

### 1.2.0 (26 December 2026)

- The download now includes the licences of the third-party software it contains.

### 1.1.0 (24 December 2026)

- Added named messages, set with `messages` and `defaultMessage`. Each can be plain
  text, a list of lines, TwiML or a web address.
- You can choose a message by adding its name to the command.
- The help now lists your messages.
- Settings files that use `twimlUrl` still work.

### 1.0.0 (24 December 2026)

- First release.

## Licence

[MIT](LICENSE). The download also contains other software, listed in
[THIRD-PARTY-NOTICES.txt](THIRD-PARTY-NOTICES.txt) with its licences.
