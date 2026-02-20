# Transaction Processor Architecture

This document describes the refactored transaction processing system using the **Strategy Pattern**.

## Design Pattern: Strategy Pattern

The Strategy Pattern allows you to define a family of algorithms (transaction processors), encapsulate each one, and make them interchangeable. This makes it easy to add new transaction types without modifying existing code.

## Architecture Overview

### Core Components

1. **ITransactionProcessor** - Interface that all transaction processors implement
   - `TransactionType` property - Identifies which transaction type the processor handles
   - `ProcessAsync()` method - Handles the processing logic for a specific transaction type

2. **ITransactionProcessorFactory** - Factory interface for retrieving processors
   - `GetProcessor()` method - Returns the appropriate processor for a transaction type

3. **TransactionProcessorFactory** - Implementation that manages all processors
   - Automatically registers all processors via dependency injection
   - Maps transaction types to their processors

4. **ImportService** - Orchestrates the import process
   - Parses CSV files
   - Identifies transaction types
   - Delegates processing to appropriate processors via the factory

### Transaction Processors

Each processor is a separate class handling one transaction type:

- **BuyTransactionProcessor** - Handles buy transactions, creates purchase lots and updates positions
- **SellTransactionProcessor** - Handles sell transactions, allocates from lots (FIFO) and updates positions
- **DividendTransactionProcessor** - Handles dividend payments
- **FeeTransactionProcessor** - Handles various fees
- **InterestTransactionProcessor** - Handles interest income
- **FxTransactionProcessor** - Handles FX credit and withdrawal transactions
- **TransferTransactionProcessor** - Handles deposits, withdrawals, and sweeps
- **FundConversionTransactionProcessor** - Handles fund conversion buy/sell

## Adding a New Transaction Type

To add support for a new transaction type:

1. **Create a new processor class** in `WaAccount.Degiro/Services/TransactionProcessors/`
   ```csharp
   public class MyNewTransactionProcessor : ITransactionProcessor
   {
       public TransactionType TransactionType => TransactionType.MyNewType;
       
       public async Task ProcessAsync(string userId, DegiroCsvRow row, ImportResult result, CancellationToken cancellationToken)
       {
           // Your processing logic here
       }
   }
   ```

2. **Register in dependency injection** in `ServiceCollectionExtensions.cs`
   ```csharp
   services.AddScoped<ITransactionProcessor, MyNewTransactionProcessor>();
   ```

3. **Update transaction type identification** in `ImportService.IdentifyTransactionType()` if needed
   ```csharp
   if (description.Contains("my new pattern"))
       return TransactionType.MyNewType;
   ```

That's it! The factory will automatically pick up the new processor.

## Benefits

- **Single Responsibility Principle** - Each processor handles one transaction type
- **Open/Closed Principle** - Open for extension (add new processors), closed for modification (no need to change ImportService)
- **Easy Testing** - Each processor can be tested independently
- **Maintainability** - Much easier to locate and modify logic for specific transaction types
- **Scalability** - Easy to add new transaction types as the business grows

## Dependency Injection

All processors are registered as scoped services and injected into the factory via `IEnumerable<ITransactionProcessor>`. The factory automatically builds a dictionary mapping transaction types to processors at construction time.
