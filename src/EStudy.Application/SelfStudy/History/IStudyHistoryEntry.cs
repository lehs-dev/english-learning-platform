using System.Text.Json.Serialization;

namespace EStudy.Application.SelfStudy;

[JsonDerivedType(typeof(StudyHistoryItem))]
[JsonDerivedType(typeof(StudySessionResponse))]
public interface IStudyHistoryEntry;
