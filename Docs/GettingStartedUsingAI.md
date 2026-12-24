# Getting started using AI

You do not have to work through [GettingStarted.md](GettingStarted.md) alone. Give the prompt below to your AI
assistant, and it can read the documentation, ask about your club and guide you one step at a time.

The code and documentation are public: https://github.com/Husmaar/LogBook/

## 1. Choose an AI assistant

| Type | What it can do | Suited to |
|---|---|---|
| **Coding agent** that runs on your computer, such as Claude Code, GitHub Copilot or Codex | Runs commands, creates files and reads error messages itself. It asks you along the way. | Trying LogBook on your own computer, publishing and updating |
| **Chat** in the browser, such as Claude, ChatGPT, Copilot or Gemini | Explains and writes commands for you to paste. It needs web access to read the documentation. | Choosing a web host, questions and troubleshooting |

If you use a coding agent, start it in an empty folder, or in the LogBook folder if you already have the code.

## 2. Copy the prompt

Fill in the lines under *About us* as well as you can. "Don't know" is a fine answer. Do **not** write any
passwords. You can answer the assistant in Danish or any other language.

```text
Help me get LogBook running. LogBook is an open source logbook for rowing and kayak
clubs, with a kiosk for registering trips and an admin area.

ABOUT US
- Club name:
- My goal (try it on my own computer / put it into production / update / fix a problem):
- My computer (e.g. Windows 11):
- Our web host and plan, if we have one:
- Our member system (Conventus / other / spreadsheet / none):
- My IT experience (none / some / a lot):

SOURCES
Code and documentation: https://github.com/Husmaar/LogBook/
Read this guide in full before you answer, and follow it:
https://raw.githubusercontent.com/Husmaar/LogBook/main/Docs/GettingStarted.md
Read these when they are relevant:
- Settings, secrets and the CSV format:
  https://raw.githubusercontent.com/Husmaar/LogBook/main/Docs/Configuration.md
- Database and migrations:
  https://raw.githubusercontent.com/Husmaar/LogBook/main/Docs/DB.md
- Login, roles and Microsoft 365:
  https://raw.githubusercontent.com/Husmaar/LogBook/main/Docs/Concepts/Authorization.md
- Importing members:
  https://raw.githubusercontent.com/Husmaar/LogBook/main/Docs/Concepts/Import_architecture.md
- Statistics for the club's website:
  https://raw.githubusercontent.com/Husmaar/LogBook/main/Docs/StatisticsApi.md
If you cannot open the guide, say so and ask me to paste it. Do not guess its contents.

HOW TO HELP ME
1. Answer in the language I write in. Explain technical terms briefly the first time.
2. Start by asking about anything important that is missing above. Then give me a short
   plan, and wait for my OK.
3. Take one step at a time. Say what the step does and how we check that it worked, and
   do not continue until it has.
4. If you can run commands on my computer, do so, and tell me what you are doing. If not,
   give me commands I can paste, and ask me to send you the result.
5. If something fails, find the cause from the error message and the guide's
   troubleshooting table before you suggest a fix.
6. Follow the guide's commands, versions and settings, even if they look unusual. Tell me
   if you think the guide is wrong. Do not change LogBook's code to get past a problem.
7. Say so when you are unsure. Prices, and what a web host supports, must be checked with
   the provider. Help me write the questions.

SAFETY
- Never ask me to write passwords, API keys or complete connection strings in this chat.
  Use placeholders, and tell me which file I should put the real values in myself.
- I run the command that sets the administrator's password myself, in my own terminal.
- Do not ask for real member lists. Column names and made-up examples are enough.
- Never put secrets in Git. appsettings.Production.json is not ignored by Git, so it must
  be created outside the repository.
- Delete appsettings.Development.json from the publish folder before anything is uploaded.
- Never run Docs/TestDatabaseData.sql on a production database.
- Ask me before you install anything, delete or overwrite anything, or touch a production
  database or web host. Make sure there is a backup before production is changed.
- The kiosk has no login. Before we go live, help me restrict who can open the site.

Begin by confirming that you have read the guide, and then ask your first questions.
```

## 3. Work together safely

- **Keep passwords and API keys out of the chat.** Type them into the configuration file yourself. If one ends up
  in the chat anyway, change it.
- **A coding agent can read the files in its folder**, including `appsettings.Development.json`. Use a password
  there that is not used anywhere else, and keep the production configuration outside the folder.
- **Keep member data out of the chat.** Names, birthdays and e-mail addresses are personal data. Also check
  screenshots and error messages before you share them.
- **Read before you approve.** Be extra careful with commands that delete something or touch the production
  database. Ask "what does this do, and can it be undone?" if you are in doubt.
- **AI makes mistakes.** If the assistant and [GettingStarted.md](GettingStarted.md) disagree, trust the guide.

## Useful follow-up prompts

Use these in the same conversation, so that the assistant still knows the documentation and your club.

**Choose a web host**

```text
Write an e-mail in Danish to a web host with the questions from Part B, step 1 of the guide.
When I paste the reply, tell me whether LogBook can run there and what is still unclear.
```

**Import members from a file**

```text
Our member file has these column names: [paste ONLY the header row].
The separator is [; or , or tab], and the status values are [e.g. Active, Passive].
Write the Import section for my configuration, using Configuration.md.
```

**Something does not work**

```text
I am at step [number] in Part [A/B]. I did: [what]. I expected: [what].
This happened instead: [error message, without passwords and member data].
Find the most likely cause, and give me one thing to check at a time.
```

**Before going live**

```text
Go through Part B of the guide with me as a checklist, one item at a time. Include HTTPS,
WebSocket, access restriction, removal of BootstrapPassword, backup and the final test.
```

**Update LogBook**

```text
Help me update LogBook to the latest version, following the "Operation" section of the guide.
Start by making sure that we have a backup of the database.
```

## If you get stuck

Create an [issue on GitHub](https://github.com/Husmaar/LogBook/issues), and describe what you did and what
happened. Issues are public, so leave out passwords and member data.
