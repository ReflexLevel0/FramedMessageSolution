# FramedMessageSolution
This is a simple client-server application that was made for Global Payments.

## Database definition
Database definition can be found in ./postgres/init-scripts/init.sql.
It consists of a single table (TRANSACTION) with 4 fields (TRANSACTION_ID, TRANSACTION_TYPE, AMOUNT and CURRENCY).

## Running the applications
There are two ways of running the applications: manually or with Docker.

### Docker run (recommended)
To run the applications with Docker:
1. install Docker
2. set:
- server port in ./.env file (see ./.example.env for reference)
- Postgres user and password (see ./postgres/.example.env for reference) in ./postgres/.env
- (optionally) change client input file in ./compose.yaml under 'services.framed_message_client.environment.INPUT_FILE' (IMPORTANT: file has to be in ./FramedMessageClient/input directory or else client won't be able to find the file)
3. run "docker compose up" from root directory

### Manual run
To run the applications manually:
1. install .NET 11 and PostgreSQL
2. create a Postgres database using the ./postgres/init-scripts/init.sql file
3. store Postgres database user and password in ./postgres/.env (see ./postgres/.example.env for reference)
4. store the connection string for the database in ./FramedMessageServer/appsettings.json (example appsettings.json file can be found in the same directory)
5. navigate into FramedMessageServer and run: "dotnet run [ip] [port]" and change IP and port to actual values (e.g. "dotnet run 127.0.0.1 12000")
6. in another terminal, navigate into FramedMessageClient and run "dotnet run [server IP] [server port] [input file]" and change server IP, server port and input file to actual values (e.g. "dotnet run 127.0.0.1 12000 input/sample-input-ascii.bin")
7. after running both the server and client, data should be written to "FramedMessageTesting/bin/Debug/net11.0/sample-output-utf8-[clientId].txt" file, with clientId being some number, and data should be written to the database

## Design notes
In order to not overcomplicate things, certain features were left out or simplified. This includes:
1. no limit on concurrent connections to the server
2. limited unit tests (e.g. some tests could be run with more input parameters in order to test edge cases)

## Tests
All tests are located in ./FramedMessageTesting and can be run by navigating to that directory and running "dotnet test".
This includes 6 client tests, 2 server tests and 1 integration test.