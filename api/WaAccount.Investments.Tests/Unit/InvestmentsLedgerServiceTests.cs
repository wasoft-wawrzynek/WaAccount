using FluentAssertions;
using WaAccount.Investments.Database.Models;
using WaAccount.Investments.Database.Repositories;
using WaAccount.Investments.Services;

namespace WaAccount.Investments.Tests.Unit;

public class InvestmentsLedgerServiceTests
{
    [Fact]
    public void BuildState_WhenDepositWithdrawalAndLoanOperationsAreProvided_ComputesBalances()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, InvestmentAccountKind>
        {
            [1] = InvestmentAccountKind.CapitalProtected,
            [10] = InvestmentAccountKind.Loan,
        };

        var operations = new List<InvestmentOperation>
        {
            new()
            {
                Id = 1,
                UserId = "u1",
                Type = InvestmentOperationType.Deposit,
                Amount = 1000m,
                DestinationAccountId = 1,
                Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 2,
                UserId = "u1",
                Type = InvestmentOperationType.LoanDisbursement,
                SourceAccountId = 1,
                DestinationAccountId = 10,
                Amount = 200m,
                Date = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 3,
                UserId = "u1",
                Type = InvestmentOperationType.LoanRepayment,
                SourceAccountId = 10,
                DestinationAccountId = 1,
                Amount = 50m,
                Date = new DateTime(2026, 1, 8, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 4,
                UserId = "u1",
                Type = InvestmentOperationType.Withdrawal,
                SourceAccountId = 1,
                Amount = 100m,
                Date = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc)
            }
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
        var accountKindsById = new Dictionary<int, InvestmentAccountKind>
        {
            [1] = InvestmentAccountKind.CapitalProtected,
        };

        var operations = new List<InvestmentOperation>
        {
            new()
            {
                Id = 1,
                UserId = "u1",
                Type = InvestmentOperationType.Withdrawal,
                SourceAccountId = 1,
                Amount = 10m,
                Date = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        var action = () => service.BuildState(operations, accountKindsById);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*balance cannot be negative*");
    }

    [Fact]
    public void BuildState_WhenRepaymentExceedsLoanBalance_Throws()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, InvestmentAccountKind>
        {
            [1] = InvestmentAccountKind.CapitalProtected,
            [11] = InvestmentAccountKind.Loan,
        };

        var operations = new List<InvestmentOperation>
        {
            new()
            {
                Id = 1,
                UserId = "u1",
                Type = InvestmentOperationType.Deposit,
                Amount = 1000m,
                DestinationAccountId = 1,
                Date = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 2,
                UserId = "u1",
                Type = InvestmentOperationType.LoanDisbursement,
                SourceAccountId = 1,
                DestinationAccountId = 11,
                Amount = 100m,
                Date = new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 3,
                UserId = "u1",
                Type = InvestmentOperationType.LoanRepayment,
                SourceAccountId = 11,
                DestinationAccountId = 1,
                Amount = 120m,
                Date = new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        var action = () => service.BuildState(operations, accountKindsById);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*balance cannot be negative*");
    }

    [Fact]
    public void BuildState_WhenIncomeCreditAndMarketValuationAreProvided_ComputesSignedAdjustment()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, InvestmentAccountKind>
        {
            [1] = InvestmentAccountKind.CapitalProtected,
            [2] = InvestmentAccountKind.MarketValued,
        };

        var operations = new List<InvestmentOperation>
        {
            new()
            {
                Id = 1,
                UserId = "u1",
                Type = InvestmentOperationType.Deposit,
                Amount = 500m,
                DestinationAccountId = 1,
                Date = new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 2,
                UserId = "u1",
                Type = InvestmentOperationType.IncomeCredit,
                Amount = 50m,
                DestinationAccountId = 1,
                Date = new DateTime(2026, 4, 2, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 3,
                UserId = "u1",
                Type = InvestmentOperationType.Deposit,
                Amount = 200m,
                DestinationAccountId = 2,
                Date = new DateTime(2026, 4, 3, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 4,
                UserId = "u1",
                Type = InvestmentOperationType.MarketValuationAdjustment,
                Amount = -30m,
                DestinationAccountId = 2,
                Date = new DateTime(2026, 4, 4, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        var state = service.BuildState(operations, accountKindsById);

        state.TotalDeposited.Should().Be(700m);
        state.MainBalance.Should().Be(720m);
        state.AccountBalances[1].Should().Be(550m);
        state.AccountBalances[2].Should().Be(170m);
    }

    [Fact]
    public void BuildState_WhenTransferHasDestinationAmount_CreditsDestinationWithDestinationAmount()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, InvestmentAccountKind>
        {
            [1] = InvestmentAccountKind.CapitalProtected,
            [2] = InvestmentAccountKind.MarketValued,
        };

        var operations = new List<InvestmentOperation>
        {
            new()
            {
                Id = 1,
                UserId = "u1",
                Type = InvestmentOperationType.Deposit,
                Amount = 1000m,
                DestinationAccountId = 1,
                Date = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 2,
                UserId = "u1",
                Type = InvestmentOperationType.Transfer,
                SourceAccountId = 1,
                DestinationAccountId = 2,
                Amount = 400m,
                DestinationAmount = 100m,
                Date = new DateTime(2026, 5, 2, 0, 0, 0, DateTimeKind.Utc)
            }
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
        var accountKindsById = new Dictionary<int, InvestmentAccountKind>
        {
            [1] = InvestmentAccountKind.CapitalProtected,
            [2] = InvestmentAccountKind.MarketValued,
        };
        var accountCurrenciesById = new Dictionary<int, string>
        {
            [1] = "PLN",
            [2] = "EUR",
        };

        var operations = new List<InvestmentOperation>
        {
            new()
            {
                Id = 1,
                UserId = "u1",
                Type = InvestmentOperationType.Deposit,
                Amount = 10000m,
                DestinationAccountId = 1,
                Date = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 2,
                UserId = "u1",
                Type = InvestmentOperationType.Transfer,
                SourceAccountId = 1,
                DestinationAccountId = 2,
                Amount = 4300m,
                DestinationAmount = 1000m,
                Date = new DateTime(2026, 11, 1, 1, 0, 0, DateTimeKind.Utc)
            }
        };

        var state = service.BuildState(operations, accountKindsById, accountCurrenciesById);

        state.AccountBalances[1].Should().Be(5700m);
        state.AccountBalances[2].Should().Be(1000m);
        state.MainBalance.Should().Be(5700m);
        state.Operations.Last().MainBalanceAfter.Should().Be(5700m);
    }

    [Fact]
    public void BuildState_WhenForeignCurrencyDepositHasDestinationAmount_CreditsDestinationWithDestinationAmount()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]), new StubAccountRepository([]));
        var accountKindsById = new Dictionary<int, InvestmentAccountKind>
        {
            [1] = InvestmentAccountKind.MarketValued,
        };
        var accountCurrenciesById = new Dictionary<int, string>
        {
            [1] = "EUR",
        };

        var operations = new List<InvestmentOperation>
        {
            new()
            {
                Id = 1,
                UserId = "u1",
                Type = InvestmentOperationType.Deposit,
                Amount = 12000m,
                DestinationAmount = 2642.73m,
                DestinationAccountId = 1,
                Date = new DateTime(2026, 11, 4, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        var state = service.BuildState(operations, accountKindsById, accountCurrenciesById);

        state.TotalDeposited.Should().Be(12000m);
        state.AccountBalances[1].Should().Be(2642.73m);
        state.MainBalance.Should().Be(0m);
    }

    private sealed class StubOperationRepository(List<InvestmentOperation> operations) : IInvestmentOperationRepository
    {
        public Task<List<InvestmentOperation>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.Where(item => item.UserId == userId).ToList());

        public Task<List<InvestmentOperation>> GetByAccountIdAsync(string userId, int accountId, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.Where(item => item.UserId == userId && (item.SourceAccountId == accountId || item.DestinationAccountId == accountId)).ToList());

        public Task<(List<InvestmentOperation> Items, int TotalCount)> GetExternalFlowOperationsPageAsync(
            string userId,
            IReadOnlyCollection<InvestmentOperationType> types,
            int? year,
            int skip,
            int take,
            CancellationToken cancellationToken = default)
        {
            var query = operations
                .Where(item => item.UserId == userId && types.Contains(item.Type));

            if (year.HasValue)
            {
                query = query.Where(item => item.Date.Year == year.Value);
            }

            var ordered = query
                .OrderByDescending(item => item.Date)
                .ThenByDescending(item => item.Id)
                .ToList();

            var totalCount = ordered.Count;
            var items = ordered
                .Skip(skip)
                .Take(take)
                .ToList();

            return Task.FromResult((items, totalCount));
        }

        public Task<InvestmentOperation?> GetByIdAsync(int operationId, string userId, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.FirstOrDefault(item => item.UserId == userId && item.Id == operationId));

        public Task<bool> HasInterestAccrualAsync(int destinationAccountId, int year, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.Any(item => item.DestinationAccountId == destinationAccountId && item.InterestYear == year && item.Type == InvestmentOperationType.LoanInterestAccrual));

        public Task<InvestmentOperation> AddAsync(InvestmentOperation operation, CancellationToken cancellationToken = default)
        {
            operations.Add(operation);
            return Task.FromResult(operation);
        }

        public Task UpdateAsync(InvestmentOperation operation, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task DeleteAsync(InvestmentOperation operation, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    private sealed class StubAccountRepository(List<InvestmentAccount> accounts) : IInvestmentAccountRepository
    {
        public Task<List<InvestmentAccount>> GetByUserIdAsync(string userId, bool includeArchived, CancellationToken cancellationToken = default)
            => Task.FromResult(accounts.Where(item => item.UserId == userId && (includeArchived || !item.IsArchived)).ToList());

        public Task<InvestmentAccount?> GetByIdAsync(int accountId, string userId, CancellationToken cancellationToken = default)
            => Task.FromResult(accounts.FirstOrDefault(item => item.UserId == userId && item.Id == accountId));

        public Task<List<InvestmentAccount>> GetByIdsAsync(string userId, IReadOnlyCollection<int> accountIds, CancellationToken cancellationToken = default)
            => Task.FromResult(accounts.Where(item => item.UserId == userId && accountIds.Contains(item.Id)).ToList());

        public Task<InvestmentAccount> AddAsync(InvestmentAccount account, CancellationToken cancellationToken = default)
        {
            accounts.Add(account);
            return Task.FromResult(account);
        }

        public Task UpdateAsync(InvestmentAccount account, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }
}
