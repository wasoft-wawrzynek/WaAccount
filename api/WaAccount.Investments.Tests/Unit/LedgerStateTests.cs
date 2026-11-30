using FluentAssertions;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Tests.Unit;

public class LedgerStateTests
{
    [Fact]
    public void Build_WhenExternalFlowsAndLoanTransfersAreProvided_ComputesBalances()
    {
        var accounts = new List<Account>
        {
            CreateAccount(1, AccountType.CapitalProtected),
            CreateAccount(10, AccountType.Loan),
        };

        var operations = new List<Operation>
        {
            CreateExternalFlowOperation(
                id: 1,
                userId: "u1",
                accountId: 1,
                signedExternalAmount: 1000m,
                date: new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransferOperation(
                id: 2,
                userId: "u1",
                sourceAccountId: 1,
                destinationAccountId: 10,
                sourceAmount: 200m,
                destinationAmount: 200m,
                date: new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransferOperation(
                id: 3,
                userId: "u1",
                sourceAccountId: 10,
                destinationAccountId: 1,
                sourceAmount: 50m,
                destinationAmount: 50m,
                date: new DateTime(2026, 1, 8, 0, 0, 0, DateTimeKind.Utc)),
            CreateExternalFlowOperation(
                id: 4,
                userId: "u1",
                accountId: 1,
                signedExternalAmount: -100m,
                date: new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc))
        };

        var state = LedgerState.Build(operations, accounts);

        state.MainBalance.Should().Be(750m);
        state.TotalDeposited.Should().Be(1000m);
        state.TotalWithdrawn.Should().Be(100m);
        state.TotalLoanDisbursed.Should().Be(200m);
        state.TotalLoanRepaid.Should().Be(50m);
        state.AccountBalances[10].Should().Be(150m);
        state.Operations.Should().HaveCount(4);
    }

    [Fact]
    public void Build_WhenMainBalanceWouldGoNegative_Throws()
    {
        var accounts = new List<Account>
        {
            CreateAccount(1, AccountType.CapitalProtected),
        };

        var operations = new List<Operation>
        {
            CreateExternalFlowOperation(
                id: 1,
                userId: "u1",
                accountId: 1,
                signedExternalAmount: -10m,
                date: new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc))
        };

        var action = () => LedgerState.Build(operations, accounts);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*balance cannot be negative*");
    }

    [Fact]
    public void Build_WhenRepaymentExceedsLoanBalance_Throws()
    {
        var accounts = new List<Account>
        {
            CreateAccount(1, AccountType.CapitalProtected),
            CreateAccount(11, AccountType.Loan),
        };

        var operations = new List<Operation>
        {
            CreateExternalFlowOperation(
                id: 1,
                userId: "u1",
                accountId: 1,
                signedExternalAmount: 1000m,
                date: new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransferOperation(
                id: 2,
                userId: "u1",
                sourceAccountId: 1,
                destinationAccountId: 11,
                sourceAmount: 100m,
                destinationAmount: 100m,
                date: new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransferOperation(
                id: 3,
                userId: "u1",
                sourceAccountId: 11,
                destinationAccountId: 1,
                sourceAmount: 120m,
                destinationAmount: 120m,
                date: new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc))
        };

        var action = () => LedgerState.Build(operations, accounts);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*balance cannot be negative*");
    }

    [Fact]
    public void Build_WhenIncomeCreditAndMarketValuationAreProvided_ComputesSignedAdjustment()
    {
        var accounts = new List<Account>
        {
            CreateAccount(1, AccountType.CapitalProtected),
            CreateAccount(2, AccountType.MarketValued),
        };

        var operations = new List<Operation>
        {
            CreateExternalFlowOperation(
                id: 1,
                userId: "u1",
                accountId: 1,
                signedExternalAmount: 500m,
                date: new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateSingleInternalOperation(
                id: 2,
                userId: "u1",
                type: OperationType.IncomeCredit,
                accountId: 1,
                signedAmount: 50m,
                date: new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc)),
            CreateExternalFlowOperation(
                id: 3,
                userId: "u1",
                accountId: 2,
                signedExternalAmount: 200m,
                date: new DateTime(2026, 4, 3, 0, 0, 0, DateTimeKind.Utc)),
            CreateSingleInternalOperation(
                id: 4,
                userId: "u1",
                type: OperationType.MarketValuationAdjustment,
                accountId: 2,
                signedAmount: -30m,
                date: new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc))
        };

        var state = LedgerState.Build(operations, accounts);

        state.TotalDeposited.Should().Be(700m);
        state.MainBalance.Should().Be(720m);
        state.AccountBalances[1].Should().Be(550m);
        state.AccountBalances[2].Should().Be(170m);
    }

    [Fact]
    public void Build_ProjectsDestinationAccountBalanceAfterPerAccount()
    {
        var accounts = new List<Account>
        {
            CreateAccount(1, AccountType.CapitalProtected),
            CreateAccount(2, AccountType.MarketValued),
        };

        var operations = new List<Operation>
        {
            CreateExternalFlowOperation(
                id: 1,
                userId: "u1",
                accountId: 1,
                signedExternalAmount: 500m,
                date: new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateExternalFlowOperation(
                id: 2,
                userId: "u1",
                accountId: 2,
                signedExternalAmount: 200m,
                date: new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc)),
            CreateSingleInternalOperation(
                id: 3,
                userId: "u1",
                type: OperationType.MarketValuationAdjustment,
                accountId: 2,
                signedAmount: -30m,
                date: new DateTime(2026, 4, 3, 0, 0, 0, DateTimeKind.Utc)),
            CreateExternalFlowOperation(
                id: 4,
                userId: "u1",
                accountId: 1,
                signedExternalAmount: -100m,
                date: new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc))
        };

        var state = LedgerState.Build(operations, accounts);
        var byId = state.Operations.ToDictionary(item => item.Operation.Id);

        // The valuation reports its own account's value, not the cross-account main balance.
        byId[3].DestinationAccountBalanceAfter.Should().Be(170m);
        byId[3].MainBalanceAfter.Should().Be(670m);
        byId[2].DestinationAccountBalanceAfter.Should().Be(200m);
        byId[4].DestinationAccountBalanceAfter.Should().BeNull();
    }

    [Fact]
    public void Build_WhenTransferHasDestinationAmount_CreditsDestinationWithDestinationAmount()
    {
        var accounts = new List<Account>
        {
            CreateAccount(1, AccountType.CapitalProtected),
            CreateAccount(2, AccountType.MarketValued),
        };

        var operations = new List<Operation>
        {
            CreateExternalFlowOperation(
                id: 1,
                userId: "u1",
                accountId: 1,
                signedExternalAmount: 1000m,
                date: new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransferOperation(
                id: 2,
                userId: "u1",
                sourceAccountId: 1,
                destinationAccountId: 2,
                sourceAmount: 400m,
                destinationAmount: 100m,
                date: new DateTime(2026, 5, 2, 0, 0, 0, DateTimeKind.Utc))
        };

        var state = LedgerState.Build(operations, accounts);

        state.AccountBalances[1].Should().Be(600m);
        state.AccountBalances[2].Should().Be(100m);
        state.MainBalance.Should().Be(700m);
    }

    [Fact]
    public void Build_WhenTransferMovesFundsToDifferentCurrency_MainBalanceCountsOnlyPlnAccounts()
    {
        var accounts = new List<Account>
        {
            CreateAccount(1, AccountType.CapitalProtected, "PLN"),
            CreateAccount(2, AccountType.MarketValued, "EUR"),
        };

        var operations = new List<Operation>
        {
            CreateExternalFlowOperation(
                id: 1,
                userId: "u1",
                accountId: 1,
                signedExternalAmount: 10000m,
                date: new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)),
            CreateTransferOperation(
                id: 2,
                userId: "u1",
                sourceAccountId: 1,
                destinationAccountId: 2,
                sourceAmount: 4300m,
                destinationAmount: 1000m,
                date: new DateTime(2026, 11, 1, 1, 0, 0, DateTimeKind.Utc))
        };

        var state = LedgerState.Build(operations, accounts);

        state.AccountBalances[1].Should().Be(5700m);
        state.AccountBalances[2].Should().Be(1000m);
        state.MainBalance.Should().Be(5700m);
        state.Operations.Last().MainBalanceAfter.Should().Be(5700m);
    }

    [Fact]
    public void Build_WhenForeignCurrencyExternalFlowUsesDestinationAmount_CreditsDestinationWithStoredAmount()
    {
        var accounts = new List<Account>
        {
            CreateAccount(1, AccountType.MarketValued, "EUR"),
        };

        var operations = new List<Operation>
        {
            CreateExternalFlowOperation(
                id: 1,
                userId: "u1",
                accountId: 1,
                signedExternalAmount: 10000m,
                signedInternalAmount: 2642.73m,
                date: new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc))
        };

        var state = LedgerState.Build(operations, accounts);

        state.TotalDeposited.Should().Be(10000m);
        state.AccountBalances[1].Should().Be(2642.73m);
        state.MainBalance.Should().Be(0m);
    }

    [Fact]
    public void Build_WhenIncomeCreditAmountIsNotPositive_Throws()
    {
        var accounts = new List<Account> { CreateAccount(1, AccountType.CapitalProtected) };
        var operations = new List<Operation>
        {
            CreateSingleInternalOperation(id: 1, userId: "u1", type: OperationType.IncomeCredit, accountId: 1, signedAmount: -5m, date: new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc)),
        };

        var action = () => LedgerState.Build(operations, accounts);

        action.Should().Throw<InvalidOperationException>().WithMessage("Operation 1 (IncomeCredit) has invalid entries.");
    }

    [Fact]
    public void Build_WhenExternalFlowHasNoExternalEntry_Throws()
    {
        var accounts = new List<Account> { CreateAccount(1, AccountType.CapitalProtected) };
        var deposit = CreateExternalFlowOperation(id: 1, userId: "u1", accountId: 1, signedExternalAmount: 100m, date: new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc));
        deposit.ExternalOperationEntries = [];

        var action = () => LedgerState.Build([deposit], accounts);

        action.Should().Throw<InvalidOperationException>().WithMessage("Operation 1 (ExternalFlow) has invalid entries.");
    }

    [Fact]
    public void Build_WhenTransferHasNoDestinationEntry_Throws()
    {
        var accounts = new List<Account> { CreateAccount(1, AccountType.CapitalProtected), CreateAccount(2, AccountType.MarketValued) };
        var transfer = CreateTransferOperation(id: 1, userId: "u1", sourceAccountId: 1, destinationAccountId: 2, sourceAmount: 10m, destinationAmount: 10m, date: new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc));
        transfer.InternalOperationEntries = [.. transfer.InternalOperationEntries.Where(item => item.Amount < 0)];

        var action = () => LedgerState.Build([transfer], accounts);

        action.Should().Throw<InvalidOperationException>().WithMessage("Operation 1 (Transfer) has invalid entries.");
    }

    private static Operation CreateExternalFlowOperation(
        int id,
        string userId,
        int accountId,
        decimal signedExternalAmount,
        DateTime date,
        decimal? signedInternalAmount = null)
    {
        var internalAmount = signedInternalAmount ?? signedExternalAmount;

        return new Operation
        {
            Id = id,
            UserId = userId,
            Type = OperationType.ExternalFlow,
            Date = date,
            CreatedAt = date,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = accountId,
                    Amount = internalAmount,
                }
            ],
            ExternalOperationEntries =
            [
                new ExternalOperationEntry
                {
                    Amount = signedExternalAmount,
                    CurrencyCode = "PLN",
                }
            ]
        };
    }

    private static Operation CreateSingleInternalOperation(
        int id,
        string userId,
        OperationType type,
        int accountId,
        decimal signedAmount,
        DateTime date)
    {
        return new Operation
        {
            Id = id,
            UserId = userId,
            Type = type,
            Date = date,
            CreatedAt = date,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = accountId,
                    Amount = signedAmount,
                }
            ],
            ExternalOperationEntries = []
        };
    }

    private static Operation CreateTransferOperation(
        int id,
        string userId,
        int sourceAccountId,
        int destinationAccountId,
        decimal sourceAmount,
        decimal destinationAmount,
        DateTime date)
    {
        return new Operation
        {
            Id = id,
            UserId = userId,
            Type = OperationType.Transfer,
            Date = date,
            CreatedAt = date,
            InternalOperationEntries =
            [
                new InternalOperationEntry
                {
                    AccountId = sourceAccountId,
                    Amount = -sourceAmount,
                },
                new InternalOperationEntry
                {
                    AccountId = destinationAccountId,
                    Amount = destinationAmount,
                }
            ],
            ExternalOperationEntries = []
        };
    }

    private static Account CreateAccount(int id, AccountType accountType, string currencyCode = "PLN") => new Account
    {
        Id = id,
        UserId = "u1",
        Name = $"Account {id}",
        AccountType = accountType,
        CurrencyCode = currencyCode,
        IsActive = true,
    };
}
