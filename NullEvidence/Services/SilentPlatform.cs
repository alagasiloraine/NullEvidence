using NullEvidence.ViewModels;

namespace NullEvidence.Services;

internal static class SilentPlatform
{
    internal static readonly CaseContent Content = new(Briefing, new(StringComparer.OrdinalIgnoreCase)
    {
        "Stations", "TrainRoutes", "TrainSchedules", "Passengers", "TransitCards", "TicketTransactions",
        "PassengerJourneys", "RailwayEmployees", "StaffSchedules", "WitnessStatements", "LostAndFound",
        "Messages", "FinancialTransactions", "IncidentReports", "ArchivedRecords", "MissingPersonReports"
    }, SilentPlatformEvidence.Rules, SilentPlatformEvidence.Objectives, SilentPlatformEvidence.Achieved, SilentPlatformStory.Events);

    private static CaseIntroductionViewModel Briefing(CaseCard file, SettingsViewModel settings) => new(
        file, settings,
        [
            new("P102", "Lucia Navarro", "Florist",
                "Isabelle's older sister runs a flower shop and pays the lease on their family flat. The sisters argued over a possible sale. Lucia says she waited outside Westbridge until railway staff called about the bag. She remembers seeing Theo there."),
            new("P103", "Theo Park", "Photojournalist",
                "Theo was counting on Isabelle's housing investigation for a front-page story. She asked him to hold it. He says he took the earlier N41 to cover a concert and that his photograph of Isabelle at Westbridge was taken the previous night."),
            new("P104", "Mara Ellis", "Conductor",
                "Mara worked both evening services. She had already dealt with unattended luggage this week and wants the handover times checked. She recalls a woman with a red ledger leaving C2 briefly and says the station manager told her not to hold the train."),
            new("P105", "Nico Vale", "Lost property clerk",
                "Nico signed for the contents of the last train. Recently commended for returning a valuable instrument, he now has to explain a missing passenger's belongings. He says he sealed the phone and pass together before calling Lucia."),
            new("P106", "Rhea Dizon", "Relocation claims officer",
                "Rhea handles relocation claims at Lantern Pier. Isabelle had questioned paperwork her office was due to defend at a hearing. Rhea says she left at eight, booked no crossings that month and held every appointment at the annex."),
            new("P107", "Jon Bell", "Station manager",
                "Jon oversees connections between trains and boats at Lantern Pier. A missed connection would put his decision to release N47 under scrutiny. He says two people presented a paper warrant and that he kept a signed copy."),
            new("P108", "Inez Cho", "Concert pianist",
                "Inez knew Isabelle and rode in the same carriage. She says Isabelle asked her to watch a tote for just a minute. Inez reached Westbridge without it and had to return to the property desk for a score she had left behind."),
            new("P109", "Owen Reed", "Ferry booking agent",
                "Owen handled the evening bookings during a change to the sailing schedule. A disputed fare could cost him his agency agreement. He recalls a passenger boarding alone while an escort stayed ashore. He insists he explained the change in advance.")
        ],
        [
            "Reconstruct the last northbound journey. Where does the evidence of Isabelle's movements end?",
            "Trace the tote and transit card from the carriage to the scan three days later.",
            "Compare the witness accounts with actual stop times, duty rosters and original records.",
            "Find out what Isabelle was working on and who stood to benefit from her absence."
        ],
        "21 November 2026 / Greyhaven Metropolitan Railway",
        "At 22:14 Isabelle Navarro entered Greyhaven Central for the last northbound train. N47 reached Westbridge at 22:47. Her sister waited outside. Eight minutes later the property desk logged Isabelle's canvas tote from carriage C2. Her phone and pass were inside.",
        "Isabelle, 27, audits relocation payments for families displaced by redevelopment. She was preparing for a Monday hearing. On Sunday morning her sister filed a missing-person report. Nobody had heard from Isabelle since Saturday night.",
        "At 09:13 on 24 November, the same transit card registered at Saltworks. The station had been closed to passengers for six months. Establish what the scan records before treating it as a sighting.",
        "Explain the Saltworks scan, trace Isabelle's transfer and destination, show what the person responsible knew when they made their promise, and connect the hearing to a personal benefit.",
        new MissingPerson("Isabelle Navarro", 27, "Community housing auditor", "N47", "Greyhaven Central", "Westbridge", "22:14", "22:47"));
}
