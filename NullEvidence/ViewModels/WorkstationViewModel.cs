using NullEvidence.Models.Queries;

namespace NullEvidence.ViewModels;

public sealed record SchemaColumn(string Name, string Type, bool PrimaryKey, bool NotNull);
public sealed record WorkstationViewModel(Guid Id, DateTime StartedUtc, CaseIntroductionViewModel Briefing,
    Dictionary<string, List<SchemaColumn>> Tables, List<string> Notes,
    List<string> History, List<Discovery> Evidence, List<Goal> Goals,
    List<NullEvidence.Services.Dispatch> Dispatches, List<string> ReviewedSuspects);

public sealed record Goal(string Id, string Text, bool Complete);
