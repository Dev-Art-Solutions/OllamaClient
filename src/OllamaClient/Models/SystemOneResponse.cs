namespace OllamaClient.Models;

using System.Text.Json.Serialization;

/// <summary>
/// Answers and token usage returned by a System One model.
/// </summary>
public class SystemOneResponse
{
    /// <summary>
    /// Name of the decision model.
    /// </summary>
    [JsonPropertyName("model")]
    public string Model { get; set; } = default!;

    /// <summary>
    /// Answers keyed by question name.
    /// </summary>
    [JsonPropertyName("answers")]
    public Dictionary<string, SystemOneAnswer> Answers { get; set; } = [];

    /// <summary>
    /// Token usage for the evaluation.
    /// </summary>
    [JsonPropertyName("usage")]
    public SystemOneUsage Usage { get; set; } = new();

    /// <summary>
    /// Number of prompt tokens read from the cache, when reported.
    /// </summary>
    [JsonPropertyName("prompt_eval_cached_count")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? PromptEvalCachedCount { get; set; }
}

/// <summary>
/// An answer whose populated fields depend on the question type.
/// </summary>
public class SystemOneAnswer
{
    /// <summary>
    /// Answer type, one of <c>choice</c>, <c>noul</c>, or <c>score</c>.
    /// </summary>
    [JsonPropertyName("type")]
    public string Type { get; set; } = default!;

    /// <summary>
    /// Option key with the highest probability for a choice question.
    /// </summary>
    [JsonPropertyName("choice")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Choice { get; set; }

    /// <summary>
    /// Probability of true for a yes/no question.
    /// </summary>
    [JsonPropertyName("noul")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Noul { get; set; }

    /// <summary>
    /// Probability-weighted average of the zero-based criterion indices for a score question.
    /// </summary>
    [JsonPropertyName("score")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Score { get; set; }

    /// <summary>
    /// Score criterion descriptions keyed by their zero-based indices.
    /// </summary>
    [JsonPropertyName("legend")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, string>? Legend { get; set; }

    /// <summary>
    /// Probabilities keyed by option name or score index.
    /// </summary>
    [JsonPropertyName("probabilities")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<string, double>? Probabilities { get; set; }

    /// <summary>
    /// Concentration of the probability distribution for a choice or score question, between zero and one.
    /// </summary>
    [JsonPropertyName("confidence")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Confidence { get; set; }
}

/// <summary>
/// Token counts for a System One evaluation.
/// </summary>
public class SystemOneUsage
{
    /// <summary>
    /// Total input tokens evaluated.
    /// </summary>
    [JsonPropertyName("input_tokens")]
    public int InputTokens { get; set; }

    /// <summary>
    /// Total tokens generated internally while evaluating the questions.
    /// </summary>
    [JsonPropertyName("output_tokens")]
    public int OutputTokens { get; set; }
}
