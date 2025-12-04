using System.Text;
using ArchitectureReviewer.Core.Enums;
using ArchitectureReviewer.Core.Models;
using Microsoft.Extensions.Logging;

namespace ArchitectureReviewer.LLM.DiffGeneration;

/// <summary>
/// Generates unified diff patches for suggested changes
/// </summary>
public sealed class UnifiedDiffGenerator
{
    private readonly ILogger<UnifiedDiffGenerator> _logger;

    public UnifiedDiffGenerator(ILogger<UnifiedDiffGenerator> logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Generates a mock unified diff for demonstration purposes
    /// </summary>
    public string GenerateDiff(ArchitectureSmell smell, string suggestion)
    {
        return smell.Type switch
        {
            SmellType.GodClass => GenerateGodClassRefactoringDiff(smell),
            SmellType.SingleResponsibilityViolation => GenerateSRPViolationDiff(smell),
            SmellType.TightCoupling => GenerateTightCouplingDiff(smell),
            SmellType.AnemicDomainModel => GenerateAnemicModelDiff(smell),
            _ => GenerateGenericDiff(smell)
        };
    }

    private string GenerateGodClassRefactoringDiff(ArchitectureSmell smell)
    {
        var diff = new StringBuilder();

        diff.AppendLine($"--- a/{smell.AffectedComponentName}.cs");
        diff.AppendLine($"+++ b/{smell.AffectedComponentName}.cs");
        diff.AppendLine("@@ -1,50 +1,30 @@");
        diff.AppendLine($" public class {smell.AffectedComponentName.Split('.').Last()}");
        diff.AppendLine(" {");
        diff.AppendLine("-    // Multiple responsibilities in one class");
        diff.AppendLine("-    private readonly IRepository _repository;");
        diff.AppendLine("-    private readonly IEmailService _emailService;");
        diff.AppendLine("-    private readonly ILogger _logger;");
        diff.AppendLine("-    private readonly IValidator _validator;");
        diff.AppendLine("-");
        diff.AppendLine("-    public void ProcessOrder(Order order)");
        diff.AppendLine("-    {");
        diff.AppendLine("-        // Validation logic");
        diff.AppendLine("-        if (!_validator.Validate(order)) return;");
        diff.AppendLine("-        ");
        diff.AppendLine("-        // Business logic");
        diff.AppendLine("-        order.Calculate();");
        diff.AppendLine("-        ");
        diff.AppendLine("-        // Persistence");
        diff.AppendLine("-        _repository.Save(order);");
        diff.AppendLine("-        ");
        diff.AppendLine("-        // Notification");
        diff.AppendLine("-        _emailService.SendConfirmation(order);");
        diff.AppendLine("-        ");
        diff.AppendLine("-        // Logging");
        diff.AppendLine("-        _logger.Log(\"Order processed\");");
        diff.AppendLine("-    }");
        diff.AppendLine("+    // Refactored: Single responsibility - orchestration only");
        diff.AppendLine("+    private readonly IOrderProcessor _orderProcessor;");
        diff.AppendLine("+    private readonly IOrderNotifier _orderNotifier;");
        diff.AppendLine("+");
        diff.AppendLine("+    public void ProcessOrder(Order order)");
        diff.AppendLine("+    {");
        diff.AppendLine("+        _orderProcessor.Process(order);");
        diff.AppendLine("+        _orderNotifier.NotifyCustomer(order);");
        diff.AppendLine("+    }");
        diff.AppendLine(" }");
        diff.AppendLine("");
        diff.AppendLine("+// New file: IOrderProcessor.cs");
        diff.AppendLine("+public interface IOrderProcessor");
        diff.AppendLine("+{");
        diff.AppendLine("+    void Process(Order order);");
        diff.AppendLine("+}");
        diff.AppendLine("");
        diff.AppendLine("+// New file: OrderProcessor.cs");
        diff.AppendLine("+public class OrderProcessor : IOrderProcessor");
        diff.AppendLine("+{");
        diff.AppendLine("+    private readonly IOrderValidator _validator;");
        diff.AppendLine("+    private readonly IOrderRepository _repository;");
        diff.AppendLine("+    ");
        diff.AppendLine("+    public void Process(Order order)");
        diff.AppendLine("+    {");
        diff.AppendLine("+        if (!_validator.Validate(order))");
        diff.AppendLine("+            throw new ValidationException();");
        diff.AppendLine("+        ");
        diff.AppendLine("+        order.Calculate();");
        diff.AppendLine("+        _repository.Save(order);");
        diff.AppendLine("+    }");
        diff.AppendLine("+}");

        return diff.ToString();
    }

    private string GenerateSRPViolationDiff(ArchitectureSmell smell)
    {
        var diff = new StringBuilder();

        diff.AppendLine($"--- a/{smell.AffectedComponentName}.cs");
        diff.AppendLine($"+++ b/{smell.AffectedComponentName}.cs");
        diff.AppendLine("@@ -1,30 +1,15 @@");
        diff.AppendLine("-public class UserService");
        diff.AppendLine("-{");
        diff.AppendLine("-    public void CreateUser(User user)");
        diff.AppendLine("-    {");
        diff.AppendLine("-        ValidateUser(user);");
        diff.AppendLine("-        SaveToDatabase(user);");
        diff.AppendLine("-        SendWelcomeEmail(user);");
        diff.AppendLine("-        LogActivity(user);");
        diff.AppendLine("-    }");
        diff.AppendLine("-    ");
        diff.AppendLine("-    private void ValidateUser(User user) { }");
        diff.AppendLine("-    private void SaveToDatabase(User user) { }");
        diff.AppendLine("-    private void SendWelcomeEmail(User user) { }");
        diff.AppendLine("-    private void LogActivity(User user) { }");
        diff.AppendLine("-}");
        diff.AppendLine("+public class UserService");
        diff.AppendLine("+{");
        diff.AppendLine("+    private readonly IUserRepository _repository;");
        diff.AppendLine("+    private readonly IUserValidator _validator;");
        diff.AppendLine("+    private readonly IUserNotificationService _notifier;");
        diff.AppendLine("+    ");
        diff.AppendLine("+    public void CreateUser(User user)");
        diff.AppendLine("+    {");
        diff.AppendLine("+        _validator.Validate(user);");
        diff.AppendLine("+        _repository.Save(user);");
        diff.AppendLine("+        _notifier.SendWelcomeEmail(user);");
        diff.AppendLine("+    }");
        diff.AppendLine("+}");

        return diff.ToString();
    }

    private string GenerateTightCouplingDiff(ArchitectureSmell smell)
    {
        var diff = new StringBuilder();

        diff.AppendLine($"--- a/{smell.AffectedComponentName}.cs");
        diff.AppendLine($"+++ b/{smell.AffectedComponentName}.cs");
        diff.AppendLine("@@ -1,10 +1,10 @@");
        diff.AppendLine(" public class OrderService");
        diff.AppendLine(" {");
        diff.AppendLine("-    private readonly SqlOrderRepository _repository;");
        diff.AppendLine("-    private readonly SmtpEmailService _emailService;");
        diff.AppendLine("+    private readonly IOrderRepository _repository;");
        diff.AppendLine("+    private readonly IEmailService _emailService;");
        diff.AppendLine("     ");
        diff.AppendLine("-    public OrderService()");
        diff.AppendLine("+    public OrderService(IOrderRepository repository, IEmailService emailService)");
        diff.AppendLine("     {");
        diff.AppendLine("-        _repository = new SqlOrderRepository();");
        diff.AppendLine("-        _emailService = new SmtpEmailService();");
        diff.AppendLine("+        _repository = repository;");
        diff.AppendLine("+        _emailService = emailService;");
        diff.AppendLine("     }");
        diff.AppendLine(" }");

        return diff.ToString();
    }

    private string GenerateAnemicModelDiff(ArchitectureSmell smell)
    {
        var diff = new StringBuilder();

        diff.AppendLine($"--- a/{smell.AffectedComponentName}.cs");
        diff.AppendLine($"+++ b/{smell.AffectedComponentName}.cs");
        diff.AppendLine("@@ -1,20 +1,25 @@");
        diff.AppendLine(" public class Order");
        diff.AppendLine(" {");
        diff.AppendLine("     public int Id { get; set; }");
        diff.AppendLine("     public decimal Amount { get; set; }");
        diff.AppendLine("     public OrderStatus Status { get; set; }");
        diff.AppendLine("-}");
        diff.AppendLine("-");
        diff.AppendLine("-// Business logic in service");
        diff.AppendLine("-public class OrderService");
        diff.AppendLine("-{");
        diff.AppendLine("-    public void ProcessOrder(Order order)");
        diff.AppendLine("+    ");
        diff.AppendLine("+    // Business logic moved into domain model");
        diff.AppendLine("+    public void Process()");
        diff.AppendLine("     {");
        diff.AppendLine("-        if (order.Amount < 0)");
        diff.AppendLine("-            throw new InvalidOperationException();");
        diff.AppendLine("-        order.Status = OrderStatus.Processed;");
        diff.AppendLine("+        if (Amount < 0)");
        diff.AppendLine("+            throw new InvalidOperationException(\"Amount cannot be negative\");");
        diff.AppendLine("+        ");
        diff.AppendLine("+        if (Status == OrderStatus.Processed)");
        diff.AppendLine("+            throw new InvalidOperationException(\"Order already processed\");");
        diff.AppendLine("+        ");
        diff.AppendLine("+        Status = OrderStatus.Processed;");
        diff.AppendLine("+    }");
        diff.AppendLine("+    ");
        diff.AppendLine("+    public bool CanBeCancelled()");
        diff.AppendLine("+    {");
        diff.AppendLine("+        return Status != OrderStatus.Shipped;");
        diff.AppendLine("     }");
        diff.AppendLine(" }");

        return diff.ToString();
    }

    private string GenerateGenericDiff(ArchitectureSmell smell)
    {
        var diff = new StringBuilder();

        diff.AppendLine($"--- a/{smell.AffectedComponentName}.cs");
        diff.AppendLine($"+++ b/{smell.AffectedComponentName}.cs");
        diff.AppendLine("@@ -1,5 +1,5 @@");
        diff.AppendLine($" // Suggested refactoring for: {smell.Title}");
        diff.AppendLine($" // Severity: {smell.Severity}");
        diff.AppendLine(" ");
        diff.AppendLine($"-// Current implementation has issues");
        diff.AppendLine($"+// Refactored implementation following best practices");

        return diff.ToString();
    }
}