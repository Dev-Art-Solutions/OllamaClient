namespace OllamaClient.Models;

using System.Text.Json;
using System.Text.Json.Serialization;

/// <summary>
/// Asks a System One decision model questions about shared state.
/// </summary>
public class SystemOneRequest
{
    /// <summary>
    /// Name of the decision model.
    /// </summary>
    [JsonPropertyName("model")]
    public required string Model { get; set; }

    /// <summary>
    /// Shared state as a JSON string, object, or array.
    /// </summary>
    [JsonPropertyName("state")]
    public required JsonElement State { get; set; }

    /// <summary>
    /// Named questions to evaluate against the shared state.
    /// </summary>
    [JsonPropertyName("questions")]
    public required Dictionary<string, SystemOneQuestion> Questions { get; set; }

    /// <summary>
    /// Base64-encoded images or supported WAV clips shared by the questions.
    /// </summary>
    [JsonPropertyName("images")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? Images { get; set; }

    /// <summary>
    /// How long to keep the model loaded, as a JSON duration string or number of seconds.
    /// </summary>
    [JsonPropertyName("keep_alive")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? KeepAlive { get; set; }
}

/// <summary>
/// A single choice, yes/no, or scoring question for a System One model.
/// </summary>
public class SystemOneQuestion
{
    /// <summary>
    /// Question type, one of <c>choice</c>, <c>noul</c> (yes/no), or <c>score</c>.
    /// </summary>
    [JsonPropertyName("type")]
    public required string Type { get; set; }

    /// <summary>
    /// Instructions for this question as a JSON string, object, or array.
    /// </summary>
    [JsonPropertyName("instructions")]
    public required JsonElement Instructions { get; set; }

    /// <summary>
    /// An object describing choices or yes/no outcomes, or an ordered array of descriptions for scoring.
    /// May be omitted for yes/no questions.
    /// </summary>
    [JsonPropertyName("criteria")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public JsonElement? Criteria { get; set; }
}
