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
        var service = new InvestmentsLedgerService(new StubOperationRepository([]));
        var operations = new List<InvestmentOperation>
        {
            new()
            {
                Id = 1,
                UserId = "u1",
                Type = InvestmentOperationType.Deposit,
                Amount = 1000m,
                Date = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 2,
                UserId = "u1",
                Type = InvestmentOperationType.LoanDisbursement,
                LoanId = 10,
                Amount = 200m,
                Date = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 3,
                UserId = "u1",
                Type = InvestmentOperationType.LoanRepayment,
                LoanId = 10,
                Amount = 50m,
                Date = new DateTime(2026, 1, 8, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 4,
                UserId = "u1",
                Type = InvestmentOperationType.Withdrawal,
                Amount = 100m,
                Date = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        var state = service.BuildState(operations);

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
        var service = new InvestmentsLedgerService(new StubOperationRepository([]));
        var operations = new List<InvestmentOperation>
        {
            new()
            {
                Id = 1,
                UserId = "u1",
                Type = InvestmentOperationType.Withdrawal,
                Amount = 10m,
                Date = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        var action = () => service.BuildState(operations);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*Main investment balance cannot be negative*");
    }

    [Fact]
    public void BuildState_WhenRepaymentExceedsLoanBalance_Throws()
    {
        var service = new InvestmentsLedgerService(new StubOperationRepository([]));
        var operations = new List<InvestmentOperation>
        {
            new()
            {
                Id = 1,
                UserId = "u1",
                Type = InvestmentOperationType.Deposit,
                Amount = 1000m,
                Date = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 2,
                UserId = "u1",
                Type = InvestmentOperationType.LoanDisbursement,
                LoanId = 11,
                Amount = 100m,
                Date = new DateTime(2026, 3, 2, 0, 0, 0, DateTimeKind.Utc)
            },
            new()
            {
                Id = 3,
                UserId = "u1",
                Type = InvestmentOperationType.LoanRepayment,
                LoanId = 11,
                Amount = 120m,
                Date = new DateTime(2026, 3, 3, 0, 0, 0, DateTimeKind.Utc)
            }
        };

        var action = () => service.BuildState(operations);

        action.Should().Throw<InvalidOperationException>()
            .WithMessage("*Loan repayment exceeds current loan balance*");
    }

    private sealed class StubOperationRepository(List<InvestmentOperation> operations) : IInvestmentOperationRepository
    {
        public Task<List<InvestmentOperation>> GetByUserIdAsync(string userId, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.Where(item => item.UserId == userId).ToList());

        public Task<List<InvestmentOperation>> GetByLoanIdAsync(string userId, int loanId, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.Where(item => item.UserId == userId && item.LoanId == loanId).ToList());

        public Task<InvestmentOperation?> GetByIdAsync(int operationId, string userId, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.FirstOrDefault(item => item.UserId == userId && item.Id == operationId));

        public Task<bool> HasInterestAccrualAsync(int loanId, int year, CancellationToken cancellationToken = default)
            => Task.FromResult(operations.Any(item => item.LoanId == loanId && item.InterestYear == year && item.Type == InvestmentOperationType.LoanInterestAccrual));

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
}
