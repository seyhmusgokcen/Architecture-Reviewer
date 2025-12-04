using ArchitectureReviewer.Core.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.RegularExpressions;

namespace ArchitectureReviewer.LLM.Privacy;

/// <summary>
/// Masks PII and sensitive information from prompts
/// </summary>
public sealed class PIIMasker
{
    private readonly ILogger<PIIMasker> _logger;
    private readonly LLMConfiguration _config;
    private readonly List<Regex> _piiPatterns;

    public PIIMasker(
        ILogger<PIIMasker> logger,
        LLMConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));

        _piiPatterns = _config.PIIPatterns
            .Select(pattern => new Regex(pattern, RegexOptions.Compiled | RegexOptions.IgnoreCase))
            .ToList();
    }

    /// <summary>
    /// Masks PII in the given text
    /// </summary>
    public string MaskPII(string text)
    {
        if (!_config.EnablePIIMasking)
            return text;

        var maskedText = text;
        var maskCount = 0;

        foreach (var pattern in _piiPatterns)
        {
            var matches = pattern.Matches(maskedText);

            foreach (Match match in matches)
            {
                var replacement = GenerateMask(match.Value);
                maskedText = maskedText.Replace(match.Value, replacement);
                maskCount++;
            }
        }

        if (maskCount > 0)
        {
            _logger.LogDebug("Masked {Count} PII instances in prompt", maskCount);
        }

        maskedText = MaskCommonPatterns(maskedText, ref maskCount);

        return maskedText;
    }

    private string MaskCommonPatterns(string text, ref int maskCount)
    {
        var maskedText = text;

        maskedText = MaskEmails(maskedText, ref maskCount);
        maskedText = MaskPhoneNumbers(maskedText, ref maskCount);
        maskedText = MaskIPAddresses(maskedText, ref maskCount);
        maskedText = MaskConnectionStrings(maskedText, ref maskCount);
        maskedText = MaskApiKeys(maskedText, ref maskCount);

        return maskedText;
    }

    private string MaskEmails(string text, ref int maskCount)
    {
        var emailPattern = new Regex(
            @"\b[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Z|a-z]{2,}\b",
            RegexOptions.Compiled);

        int count = 0;

        var result =  emailPattern.Replace(text, match =>
        {
            count++;
            return "[EMAIL_REDACTED]";
        });

        maskCount += count;
        return result;
    }

    private string MaskPhoneNumbers(string text, ref int maskCount)
    {
        var phonePatterns = new[]
        {
            new Regex(@"\b\d{3}[-.]?\d{3}[-.]?\d{4}\b", RegexOptions.Compiled),
            new Regex(@"\b\(\d{3}\)\s*\d{3}[-.]?\d{4}\b", RegexOptions.Compiled),
            new Regex(@"\b\+\d{1,3}\s*\d{3,14}\b", RegexOptions.Compiled)
        };

        var result = text;
        int count = 0;
        foreach (var pattern in phonePatterns)
        {
            result = pattern.Replace(result, match =>
            {
                count++;
                return "[PHONE_REDACTED]";
            });
        }
        
        maskCount += count;
        return result;
    }

    private string MaskIPAddresses(string text, ref int maskCount)
    {
        var ipPattern = new Regex(@"\b(?:\d{1,3}\.){3}\d{1,3}\b", RegexOptions.Compiled);

        int count = 0;
        var result = ipPattern.Replace(text, match =>
        {
            if (IsValidIPAddress(match.Value))
            {
                count++;
                return "[IP_REDACTED]";
            }
            return match.Value;
        });

        maskCount += count;
        return result;
    }

    private string MaskConnectionStrings(string text, ref int maskCount)
    {
        var patterns = new[]
        {
            new Regex(@"Server\s*=\s*[^;]+;", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"Database\s*=\s*[^;]+;", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"User\s+Id\s*=\s*[^;]+;", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"Password\s*=\s*[^;]+;", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"Data\s+Source\s*=\s*[^;]+;", RegexOptions.Compiled | RegexOptions.IgnoreCase)
        };

        int count = 0;
        var result = text;
        foreach (var pattern in patterns)
        {
            result = pattern.Replace(result, match =>
            {
                count++;
                return "[CONNECTION_STRING_PART_REDACTED];";
            });
        }
        maskCount += count;
        return result;
    }

    private string MaskApiKeys(string text, ref int maskCount)
    {
        var apiKeyPatterns = new[]
        {
            new Regex(@"\b[A-Za-z0-9]{32,}\b", RegexOptions.Compiled),
            new Regex(@"Bearer\s+[A-Za-z0-9\-._~+/]+=*", RegexOptions.Compiled | RegexOptions.IgnoreCase),
            new Regex(@"api[_-]?key\s*[:=]\s*['""]?[A-Za-z0-9\-._~+/]+['""]?", RegexOptions.Compiled | RegexOptions.IgnoreCase)
        };

        int count = 0;
        var result = text;
        foreach (var pattern in apiKeyPatterns)
        {
            result = pattern.Replace(result, match =>
            {
                if (match.Value.Length >= 20)
                {
                    count++;
                    return "[API_KEY_REDACTED]";
                }
                return match.Value;
            });
        }

        maskCount += count;
        return result;
    }

    private bool IsValidIPAddress(string value)
    {
        var parts = value.Split('.');
        return parts.Length == 4 && parts.All(p => int.TryParse(p, out var num) && num >= 0 && num <= 255);
    }

    private string GenerateMask(string original)
    {
        return original.Length switch
        {
            <= 10 => "[REDACTED]",
            <= 20 => "[SENSITIVE_DATA]",
            _ => "[CONFIDENTIAL_INFO]"
        };
    }
}

/// <summary>
/// Manages token budgets for LLM requests
/// </summary>
public sealed class TokenBudgetManager
{
    private readonly ILogger<TokenBudgetManager> _logger;
    private readonly LLMConfiguration _config;

    public TokenBudgetManager(
        ILogger<TokenBudgetManager> logger,
        LLMConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    /// <summary>
    /// Estimates token count for text (rough approximation)
    /// </summary>
    public int EstimateTokenCount(string text)
    {
        var words = text.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        return (int)(words.Length * 1.3);
    }

    /// <summary>
    /// Checks if text is within token budget
    /// </summary>
    public bool IsWithinBudget(string text)
    {
        var tokenCount = EstimateTokenCount(text);
        return tokenCount <= _config.MaxTokens;
    }

    /// <summary>
    /// Truncates text to fit within token budget
    /// </summary>
    public string TruncateToFit(string text)
    {
        var estimatedTokens = EstimateTokenCount(text);

        if (estimatedTokens <= _config.MaxTokens)
            return text;

        var targetLength = (int)(text.Length * (_config.MaxTokens / (double)estimatedTokens));
        targetLength = Math.Max(0, targetLength - 100);

        if (targetLength >= text.Length)
            return text;

        var truncated = text.Substring(0, targetLength);

        var lastPeriod = truncated.LastIndexOf('.');
        if (lastPeriod > targetLength / 2)
        {
            truncated = truncated.Substring(0, lastPeriod + 1);
        }

        _logger.LogDebug("Truncated prompt from {Original} to {Truncated} tokens",
            estimatedTokens, EstimateTokenCount(truncated));

        return truncated + "\n\n[Content truncated to fit token budget]";
    }

    /// <summary>
    /// Calculates remaining budget after accounting for prompt
    /// </summary>
    public int CalculateRemainingBudget(string prompt)
    {
        var promptTokens = EstimateTokenCount(prompt);
        return Math.Max(0, _config.MaxTokens - promptTokens);
    }
}