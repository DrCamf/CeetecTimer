using CeetecTimer;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

/// <summary>
/// Entry point for the machine monitoring service.
/// This application reads configuration values from an external info file, checks whether
/// the console should be visible, and periodically syncs local SQLite data to SQL Server.
/// </summary>
/// <remarks>
/// The program runs in an infinite loop and continuously polls the local database and network
/// availability. When internet access is available and there are rows to synchronize, the
/// program inserts them into SQL Server and deletes the processed local records after the
/// configured retention period.
/// </remarks>
public class Example
{
    /// <summary>
    /// Starts the timer service and initializes the synchronization loop.
    /// </summary>
    /// <remarks>
    /// This method performs the following tasks:
    /// 1. Reads the current visibility setting from the info file.
    /// 2. Shows or hides the console window depending on the value.
    /// 3. Creates the SQLite/SQL Server data access objects.
    /// 4. Reads polling interval and time unit configuration.
    /// 5. Repeatedly checks internet connectivity and transfers database data when needed.
    /// </remarks>
    public static void Main()
    {

        // Creating objects and variables 

        // Hide the console window
        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();

        // Import the ShowWindow function from user32.dll
        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        //Create the connectionstring to the database
        string machineName = Environment.MachineName;

        //string connectionstring = @"Data Source=C:\Users\THE\OneDrive - CEETEC\Dokumenter\sqlite\" + machineName + ".db";  //On own computer
        string connectionstring = @"Data Source=C:\CoatDelta\DB\" + machineName + ".db";  //On the small computer 

        DbSql dbSql = new DbSql(machineName, connectionstring);
        SimpelFunctions simpelFunctions = new SimpelFunctions();

        //machineName = "CXB28F34"; //The name of the machine that is used to create the table name in the database

        // Create the table name by removing any hyphens from the machine name
        string tablename = "maskine" + Regex.Replace(machineName, @"[-]+", "");
        // ved ny maskine

        // Create a list to store the data read from the SQLite database
        List<MaskineDato> maskineDatos = new List<MaskineDato>();

        string failLog = "log.txt"; //The log file to store any errors that occur during the execution of the program
        string infoFile = "settings.txt"; //The info file to store the time interval and elapsed time type for the timer

        string nowtimedate = "";
        string texttemp, daytime, nighttime, internet;

        internet = simpelFunctions.ReadLineFromtextfile(infoFile, 4);

        // Loop to control if internet then if the table already exists in sql server and then finally if does exists create the table
        while (true)
        {
            if (simpelFunctions.CheckForInternetConnection(internet) is false)
            {
                Task.Delay(300000); // wait 5 minutes
                continue;
            }
            else
            {
                if (dbSql.IsTableSql(tablename) == 0)   // controls if the table already exists
                {
                    for (int i = 0; i <= 3; i++)
                    {
                        if (dbSql.CreateSqlTable(tablename))  // control if the table was created
                        {
                            break;
                        }
                        else
                        {
                            if (i == 3)
                            {
                                Task.Delay(86400000).Wait();   // wait a day and start again
                                i = 0;
                                continue;
                            }
                            Task.Delay(20000).Wait(); // wait 20 seconds

                            continue;
                        }
                    }
                    break;
                }
                else
                {
                    continue;
                }
            }
        }

        // Constants for ShowWindow function
        const int SW_HIDE = 0;
        const int SW_SHOW = 5;

        DateTime now = DateTime.Now;

        // Stopwatch to get an idea how long to program use for the operations
        Stopwatch stopwatch = new Stopwatch();

        int turn;
        int timespendCount, saveDays;

        // Setting the visibility of the console
        var handle = GetConsoleWindow();
        string visible = simpelFunctions.ReadLineFromtextfile(infoFile, 5);
        visible = visible.ToLower();

        if (visible == "synlig" || visible.Substring(0, 1) == "s")
        {
            ShowWindow(handle, SW_SHOW); // Show the console window
        }
        else
        {
            ShowWindow(handle, SW_HIDE); // Hide the console window
        }

        Console.WriteLine("Starting"); // Write a message to the console indicating that the program is starting
        turn = 1;

        while (true)
        {
            // Read the time interval from the info.txt file, if it is not specified, default to 20 seconds
            timespendCount = simpelFunctions.ReadLineFromtextfile(infoFile, 3) != "" ? int.Parse(simpelFunctions.ReadLineFromtextfile(infoFile, 3)) : 4;
            // Read the elapsed time type from the info.txt file, if it is not specified, default to stopwatch.Elapsed.Minutes
            texttemp = simpelFunctions.ReadLineFromtextfile(infoFile, 2);

            texttemp = texttemp.ToLower(); // Convert the elapsed time type to lowercase to make the comparison case-insensitive

            timespendCount *= simpelFunctions.ConvertToMillisecond(texttemp); // Multiply the time interval by the elapsed time type to get the total time interval in milliseconds




            /// 
            /// Here the work begins 
            ///
            // Getting the elapsed time in hours or minutes in milliseconds
            Task.Delay(timespendCount).Wait(); // Simulate delay

            // If tried to connect to page 3 times it continues the run
            if (turn == 3) { continue; }
            internet = simpelFunctions.ReadLineFromtextfile(infoFile, 4);
            // Check for internet connection before proceeding
            if (simpelFunctions.CheckForInternetConnection(internet) is false)
            {
                using (StreamWriter w = File.AppendText(failLog))
                {
                    simpelFunctions.Log("No internet connection.", w);
                }
                turn++;
                Task.Delay(10000); // Sleep for 10 seconds before checking again

                continue; // Skip the rest of the loop and check for internet connection again
            }

            // Get the current date and time
            nowtimedate = DateTime.Now.ToString();

            // Getting the last time for daytime operation and the earliest time
            daytime = simpelFunctions.ReadLineFromtextfile(infoFile, 7);
            nighttime = simpelFunctions.ReadLineFromtextfile(infoFile, 8);

            // Getting the data from SQLite db
            maskineDatos = dbSql.GetDataSqlite(daytime, nighttime);

            // Control if the list of objects is empty
            if (maskineDatos.Count == 0) { continue; }

            // Get the table name from the info.txt file
            tablename = simpelFunctions.ReadLineFromtextfile(infoFile, 1);

            // Getting the number of days that is to be saved from deletion  
            saveDays = simpelFunctions.ReadLineFromtextfile(infoFile, 6) != "" ? int.Parse(simpelFunctions.ReadLineFromtextfile(infoFile, 6)) : 2;

            // If insert into sql server is successful delete and reset else wait 20 seconds and repeat
            for (int i = 0; i <= 3; i++)
            {
                if (dbSql.InsertIntoSqlServer(maskineDatos, tablename))
                {
                    // Delete posts in SQLite db's table
                    dbSql.DeleteFromSqlite(saveDays);

                    // Clear the list of MaskineDato objects
                    maskineDatos = new List<MaskineDato>();
                    turn = 0;
                    break;
                }
                else
                {
                    Task.Delay(20000).Wait();
                    continue;
                }
            }

        }
    }
}
