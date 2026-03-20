# 2026 .NET EF Exercise

Provides console application to run transaction processing job with mock data generation & server.

## Setup

If not already installed, please install .NET SDK 10: https://dotnet.microsoft.com/en-us/download/dotnet/10.0/.
(Please upgrade if version is less than 10.)

After installed, confirm installation by opening preferred command interpreter (e.g., cmd, PowerShell, etc.) and
running:
```
dotnet --version
```

If no errors, please install the Entity Framework Core CLI tools globally:
```
dotnet tool install --global dotnet-ef
```

Next, change to this repository's directory on your local system and build the solution:
```
dotnet build
```

After, please initialize the database using the dotnet-ef tool in the `tx-snapshot-job` project:
```
cd tx-snapshot-job
dotnet ef database update
cd ..
```

The default database will created in the tx-snapshot-job project and named `tx-ledger.db`. This
can be updated in `mock-server/appsettings.json` by setting the `ConnectionString` property.

## Running

### Optional

The `mock-gen` project automatically generates a series of mock data feed files from the current timestamp.
If desired, please change into `mock-gen` and run the project.
```
cd mock-gen
dotnet run
cd ..
```

The `mock-server` project is configured `mock-(\d+).json` files from the `mock-gen` project's folder and returns them
sequentially, resetting when the last integer in the filename is reached. (If desired, the target folder can be updated in the
sever's configuration file `mock-server/appsettings.json`; `MockDataFolder` setting).

If desired, the server can be ran in a separate command interpreter window (please ensure target TCP port is open; current
setting is 5250):
```
cd mock-server
dotnet run
```

### Transaction Processing Job

The transaction processing job can be ran as a .NET console application. If you started the server in the previous
section, it can be ran directly. If you started the server on a different port than 5250, please update the configuration
`tx-snapshot-job/appsettings.json` `SnapshotAPIUrl` to use the correct port.
```
cd tx-snapshot-job
dotnet run
```

If the server is not started and/or you want to provide the mock JSON directly, it can be supplied through a command
line argument. (It _must_ be if the server is not started). E.g.:
```
cd tx-snapshot-job
dotnet run ../mock-gen/mock-1.json
```

### Remarks
The ideal flow to hit all code branches in the job is as follows:

    1. Start mock server in separate command window:
        ```
        cd mock-server
        dotnet run
        ```
    2. In a new command window, generate mock data:
        ```
        cd mock-gen
        dotnet run
        cd ..
        ```
    3. Run Transaction Processing Job once. At this point there will be all new transactions in the `LedgerTransactions` table.
       There will also be some warnings printed to the console about transactions that are older than 24hrs and not logged in the
       table.
        ```
        cd tx-snapshot-job
        dotnet run
        ```
    4. Wait ~2min
    5. Run job again. At this point there will be some updated transactions and some Finalized/Revoked. This can be seen by
       querying the `LedgerTransactions` table again. Old entries can be found in the `TransactionHistory` table.
        ```
        dotnet run
        ```
    6. Run job once more. There should be no updates to either table, but some warnings printed to the console about previously
       finalized/revoked transactions appearing in the snapshot.
        ```
        dotnet run
        ```

# Optional Tools
HeidiSQL (https://www.heidisql.com/download.php?download=installer&place=LinkLabelRelease) is a good tool for running ad-hoc
queries on an sqlite database (if domain administrators allow this software).