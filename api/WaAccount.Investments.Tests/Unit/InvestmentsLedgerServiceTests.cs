using FluentAssertions;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Tests.Unit;

public class InvestmentsLedgerServiceTests
{
    [Fact]
    public void BuildState_WhenExternalFlowsAndLoanTransfersAreProvided_ComputesBalances()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, AccountType>
        {
            [1] = AccountType.CapitalProtected,
            [10] = AccountType.Loan,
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

        var state = service.BuildState(operations, accountKindsById);

        state.MainBalance.Should().Be(750m);
        state.TotalDeposited.Should().Be(1000m);
        state.TotalWithdrawn.Should().Be(100m);
        state.TotalLoanDisbursed.Should().Be(200m);
        state.TotalLoanRepaid.Should().Be(50m);
        state.TotalInLoans.Should().Be(150m);
        state.LoanBalances.Should().ContainKey(10);
        state.LoanBalances[10].Should().Be(150m);
        state.Operations.Should().HaveCount(4);
    }

    [Fact]
    public void BuildState_WhenMainBalanceWouldGoNegative_Throws()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, AccountType>
        {
            [1] = AccountType.CapitalProtected,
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

        var action = () => service.BuildState(operations, accountKindsById);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*balance cannot be negative*");
    }

    [Fact]
    public void BuildState_WhenRepaymentExceedsLoanBalance_Throws()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, AccountType>
        {
            [1] = AccountType.CapitalProtected,
            [11] = AccountType.Loan,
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

        var action = () => service.BuildState(operations, accountKindsById);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*balance cannot be negative*");
    }

    [Fact]
    public void BuildState_WhenIncomeCreditAndMarketValuationAreProvided_ComputesSignedAdjustment()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, AccountType>
        {
            [1] = AccountType.CapitalProtected,
            [2] = AccountType.MarketValued,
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

        var state = service.BuildState(operations, accountKindsById);

        state.TotalDeposited.Should().Be(700m);
        state.MainBalance.Should().Be(720m);
        state.AccountBalances[1].Should().Be(550m);
        state.AccountBalances[2].Should().Be(170m);
    }

    [Fact]
    public void BuildState_ProjectsDestinationAccountBalanceAfterPerAccount()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, AccountType>
        {
            [1] = AccountType.CapitalProtected,
            [2] = AccountType.MarketValued,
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

        var state = service.BuildState(operations, accountKindsById);
        var byId = state.Operations.ToDictionary(item => item.Operation.Id);

        // The valuation reports its own account's value, not the cross-account main balance.
        byId[3].DestinationAccountBalanceAfter.Should().Be(170m);
        byId[3].MainBalanceAfter.Should().Be(670m);
        byId[2].DestinationAccountBalanceAfter.Should().Be(200m);
        byId[4].DestinationAccountBalanceAfter.Should().BeNull();
    }

    [Fact]
    public void BuildState_WhenTransferHasDestinationAmount_CreditsDestinationWithDestinationAmount()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, AccountType>
        {
            [1] = AccountType.CapitalProtected,
            [2] = AccountType.MarketValued,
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

        var state = service.BuildState(operations, accountKindsById);

        state.AccountBalances[1].Should().Be(600m);
        state.AccountBalances[2].Should().Be(100m);
        state.MainBalance.Should().Be(700m);
    }

    [Fact]
    public void BuildState_WhenTransferMovesFundsToDifferentCurrency_MainBalanceCountsOnlyPlnAccounts()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, AccountType>
        {
            [1] = AccountType.CapitalProtected,
            [2] = AccountType.MarketValued,
        };
        var accountCurrenciesById = new Dictionary<int, string>
        {
            [1] = "PLN",
            [2] = "EUR",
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

        var state = service.BuildState(operations, accountKindsById, accountCurrenciesById);

        state.AccountBalances[1].Should().Be(5700m);
        state.AccountBalances[2].Should().Be(1000m);
        state.MainBalance.Should().Be(5700m);
        state.Operations.Last().MainBalanceAfter.Should().Be(5700m);
    }

    [Fact]
    public void BuildState_WhenForeignCurrencyExternalFlowUsesDestinationAmount_CreditsDestinationWithStoredAmount()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, AccountType>
        {
            [1] = AccountType.MarketValued,
        };
        var accountCurrenciesById = new Dictionary<int, string>
        {
            [1] = "EUR",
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

        var state = service.BuildState(operations, accountKindsById, accountCurrenciesById);

        state.TotalDeposited.Should().Be(10000m);
        state.AccountBalances[1].Should().Be(2642.73m);
        state.MainBalance.Should().Be(0m);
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

    private sealed class StubOperationRepository(List<Operation> operations) : IOperationRepository
    {
        public Task<List<Operation>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.Where(item => item.UserId == userId).ToList());

        public Task<List<Operation>> GetByAccountIdAsync(string userId, int accountId, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.Where(item => item.UserId == userId && item.InternalOperationEntries.Any(entry => entry.AccountId == accountId)).ToList());

        public Task<(List<Operation> Items, int TotalCount)> GetExternalFlowOperationsPageAsync(
            string userId,
            IReadOnlyCollection<ExternalFlowKind> kinds,
            int? year,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
            => throw new NotSupportedException("Not used by ledger tests.");

        public Task<Operation?> GetByIdAsync(int operationId, string userId, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.FirstOrDefault(item => item.UserId == userId && item.Id == operationId));

        public Task<bool> HasInterestAccrualAsync(int loanAccountId, int year, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.Any(item =>
                item.Type == OperationType.LoanInterestAccrual &&
                item.Date.Year == year &&
                item.InternalOperationEntries.Any(entry => entry.AccountId == loanAccountId && entry.Amount > 0)));

        public Task<Operation> AddAsync(Operation operation, IReadOnlyCollection<ValuationDeltaUpdate>? valuationUpdates = null, CancellationToken cancellationToken = default)
        {
            operations.Add(operation);
            return Task.FromResult(operation);
        }

        public Task UpdateAsync(Operation operation, IReadOnlyCollection<ValuationDeltaUpdate>? valuationUpdates = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task DeleteAsync(Operation operation, IReadOnlyCollection<ValuationDeltaUpdate>? valuationUpdates = null, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class StubAccountRepository(List<Account> accounts) : IAccountRepository
    {
        public Task<List<Account>> GetByUserIdAsync(string userId, bool includeInactive, CancellationToken cancellationToken = default)
            => Task.FromResult(accounts.Where(item => item.UserId == userId && (includeInactive || item.IsActive)).ToList());

        public Task<Account?> GetByIdAsync(int accountId, string userId, CancellationToken cancellationToken = default)
            => Task.FromResult(accounts.FirstOrDefault(item => item.UserId == userId && item.Id == accountId));

        public Task<List<Account>> GetByIdsAsync(string userId, IReadOnlyCollection<int> accountIds, CancellationToken cancellationToken = default)
            => Task.FromResult(accounts.Where(item => item.UserId == userId && accountIds.Contains(item.Id)).ToList());

        public Task<Account> AddAsync(Account account, CancellationToken cancellationToken = default)
        {
            accounts.Add(account);
            return Task.FromResult(account);
        }

        public Task UpdateAsync(Account account, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
