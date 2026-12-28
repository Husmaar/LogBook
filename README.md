# LogBook

A web-based logbook for rowing and kayak clubs, used to keep track of which boats are on the water and who is in them. It has two parts: a kiosk client for registering trips, and an admin area for managing members, boats, destinations and reservations.

## Philosophy

LogBook is built on the idea that it should be easy to use and hard to make mistakes. That means features are not added because they can be, but because they are indispensable.

## Kiosk client

The client lives at `/Client` (the site root redirects there) and is intended to run on a shared screen at the club. It requires no login, and it also adapts to small screens such as phones.

### Start a trip

A trip is registered in four steps, and members can go back and change a step along the way:

1. **Boat**: boats are grouped by type and can be searched. Boats already on the water are not listed.
2. **Crew**: one person for each seat. Members already on the water are not listed.
3. **Destination**: pick one from the list or type your own.
4. **Start time**: suggested as a few minutes from now, and can be changed.

The lists put the likely choices first: members who often use the boat or that type of boat, coxswains for the coxswain's seat, and the destinations the crew usually go to.

### See who is on the water

The front page lists all trips in progress with boat, crew, destination and start time. The list is updated live on every open screen.

### Finish or delete a trip

Members finish a trip by confirming the distance, which is filled in from the destination. Both the distance and the destination can be corrected first. LogBook does not accept 0 km, and asks for confirmation if a trip is 100 km or longer. A trip that never happened can be deleted instead.

### Report damage

From a trip in progress, members can report a boat as damaged but usable, or as unusable, with a description and a message to other members. The message is shown to the next person who picks the boat, and an unusable boat cannot be picked at all. The report is also saved in the boat's history.

### Reservations

When someone picks a boat that is reserved now or within the next three hours, the kiosk shows the reservation's message and period. This is a notice; it does not block the trip.

## Administration

The admin area lives under `/Admin` and requires a login, either with member number and password or through single sign-on such as Microsoft 365. Administrators can search, create, edit and delete:

- **Members**: contact details, status and password
- **Boats**: type, difficulty, seats, owner, condition, location, purchase details, message to members and damage history
- **Boat types, categories and difficulty levels**: how boats are grouped, and how hard they are to handle
- **Destinations**: name and distance
- **Reservations**: boat, period and message

There are two roles. An `Admin` can use all of the above and grant or revoke the `Admin` role. A `SuperAdmin` is set in the configuration and can also see the system log. See [Docs/Concepts/Authorization.md](Docs/Concepts/Authorization.md).

### Importing members

Members can be imported from one of two sources, chosen in the configuration:

- **Conventus**: fetched directly from the club's member system
- **CSV file**: upload a `.csv` export from any other member system or a spreadsheet. The column names and separator can be configured to match the file.

LogBook first shows a preview of who will be created, updated or marked as resigned, and each change can be deselected before anything is saved. The import never deletes members and can be repeated whenever the member list changes. See [CSV files](Docs/Configuration.md#csv-files) for the file format.

## Statistics

A read-only API lets the club's own website show statistics such as kilometres per member, destination and year, the latest trips, and who has improved the most. It requires an API key. See [Docs/StatisticsApi.md](Docs/StatisticsApi.md).

## Languages

LogBook supports Danish (default) and English. The language is chosen in the configuration with `Localization:UICulture` (`da-DK` or `en-US`) and applies to the whole site.

Other languages can be added: translate the texts in a new resource file, e.g. `SharedResource.de.resx`, in [LogBook.Client/Resources](LogBook.Client/Resources), and add the culture to the supported cultures in [Program.cs](LogBook.Client/Program.cs).

## Documentation

- [Docs/GettingStarted.md](Docs/GettingStarted.md): build, run and deploy LogBook
- [Docs/GettingStartedUsingAI.md](Docs/GettingStartedUsingAI.md): a prompt that lets your AI assistant guide you through it
- [Docs/Configuration.md](Docs/Configuration.md): settings, secrets and the CSV file format
- [Docs/Technical.md](Docs/Technical.md): technology, solution layout and build
- [Docs/Concepts/Authorization.md](Docs/Concepts/Authorization.md): authentication and authorization design
- [Docs/Concepts/Import_architecture.md](Docs/Concepts/Import_architecture.md): member import design
- [Docs/Concepts/Logging.md](Docs/Concepts/Logging.md): logging and the system log
- [Docs/StatisticsApi.md](Docs/StatisticsApi.md): statistics API
- [Docs/DB.md](Docs/DB.md): database and EF tooling
- [Docs/TestDatabaseData.sql](Docs/TestDatabaseData.sql): test data

## License

[MIT](LICENSE)
