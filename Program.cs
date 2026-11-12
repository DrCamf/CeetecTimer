using CeetecTimer;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

public class Example
{
    public static void Main()
    {
        DateTime now = DateTime.Now;
        // Hide the console window
        [DllImport("kernel32.dll")]
        static extern IntPtr GetConsoleWindow();

        // Import the ShowWindow function from user32.dll
        [DllImport("user32.dll")]
        static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        // Constants for ShowWindow function
        const int SW_HIDE = 0;
        const int SW_SHOW = 5;

        // Get the handle of the console window
        SimpelFunctions simpelFunctions = new SimpelFunctions();
        var handle = GetConsoleWindow();
        string visible = simpelFunctions.ReadLineFromtextfile("info.txt", 5);
        visible = visible.ToLower();

        //Console.WriteLine("Time: " + now.TimeOfDay.ToString());
        if (visible == "synlig" || visible.Substring(0, 1) == "s")
        {
            // Hide the console window
            ShowWindow(handle, SW_SHOW);
        }
        else
        {
            // Hide the console window
            ShowWindow(handle, SW_HIDE);
        }

        // Creating objects and variables 
        //Create the connectionstring to the database
        string machineName = Environment.MachineName;

        //string connectionstring = @"Data Source=C:\CoatDelta\DB\" + machineName + ".db"; //On the small computer
        string connectionstring = @"Data Source=C:\Users\THE\OneDrive - CEETEC\Dokumenter\sqlite\" + machineName + ".db"; //On own computer

        DbSql dbSql = new DbSql(machineName, connectionstring);

        machineName = "CXB28F34"; //The name of the machine that is used to create the table name in the database

        // Create the table name by removing any hyphens from the machine name
        string tablename = "maskine" + Regex.Replace(machineName, @"[-]+", "");

        // Create a list to store the data read from the SQLite database
        List<MaskineDato> maskineDatos = new List<MaskineDato>();

        string failLog = "log.txt"; //The log file to store any errors that occur during the execution of the program
        string infoFile = "info.txt"; //The info file to store the time interval and elapsed time type for the timer
        string nowtimedate = "";
        string texttemp;

        // Seeting time for running a full select on the sqlite db
        TimeSpan start = new TimeSpan(23, 30, 0);
        TimeSpan end = new TimeSpan(04, 30, 0);

        // Stopwatch to get an idea how long to program use for the operations
        Stopwatch stopwatch = new Stopwatch();

        int turn;
        int timespendCount;

        Console.WriteLine("Starting"); // Write a message to the console indicating that the program is starting
        turn = 1;

        while (true)
        {
            // Read the time interval from the info.txt file, if it is not specified, default to 20 seconds
            timespendCount = simpelFunctions.ReadLineFromtextfile(infoFile, 3) != "" ? int.Parse(simpelFunctions.ReadLineFromtextfile(infoFile, 3)) : 20;
            // Read the elapsed time type from the info.txt file, if it is not specified, default to stopwatch.Elapsed.Minutes
            texttemp = simpelFunctions.ReadLineFromtextfile(infoFile, 2);

            texttemp = texttemp.ToLower(); // Convert the elapsed time type to lowercase to make the comparison case-insensitive

            timespendCount *= simpelFunctions.ConvertToMillisecond(texttemp); // Multiply the time interval by the elapsed time type to get the total time interval in milliseconds

            // Getting the elapsed time in hours or minutes in miliiseconds
            Task.Delay(timespendCount).Wait(); // Simulate delay

            // If tried to connect to page 3 times it continues the run
            if (turn == 3) { continue; }

            // Check for internet connection before proceeding
            if (simpelFunctions.CheckForInternetConnection() is false)
            {
                using (StreamWriter w = File.AppendText(failLog))
                {
                    simpelFunctions.Log("No internet connection.", w);
                    //Console.WriteLine("No internet connection.");
                }
                turn++;
                Task.Delay(10000); // Sleep for 10 seconds before checking again

                continue; // Skip the rest of the loop and check for internet connection again
            }

            // Get the current date and time
            nowtimedate = DateTime.Now.ToString();
            //stopwatch.Start();

            // Getting the data from sqlite db
            maskineDatos = dbSql.GetDataSqlite();

            // Control if the list of objects is empty
            if (maskineDatos.Count == 0) { continue; }

            // Get the table name from the info.txt file
            tablename = simpelFunctions.ReadLineFromtextfile(infoFile, 1);

            // If insert into sql server is succesful delete and reset
            if (dbSql.InsertIntoSqlServer(maskineDatos, tablename))
            {
                int daysToSave = simpelFunctions.ReadLineFromtextfile(infoFile, 6) != "" ? int.Parse(simpelFunctions.ReadLineFromtextfile(infoFile, 6)) : 2;

                // Delete posts in sqlite db's table
                dbSql.DeleteFromSqlite(daysToSave);

                // Clear the list of MaskineDato objects
                maskineDatos = new List<MaskineDato>();
                turn = 0;
            }
            else
            {
                continue;
            }




        }

    }
}
