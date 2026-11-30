using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using System.Data;

namespace CeetecTimer
{
    public class DbSql
    {
        public string MachineName { get; set; }
        public string ConnectionString { get; set; }
        string failLog = "log.txt";
        SimpelFunctions simpelFunctions = new SimpelFunctions();

        Db db = new Db();

        /// <summary>
        /// Initializes a new instance of the <see cref="DbSql"/> class.
        /// </summary>
        /// <param name="machineName">The machine identifier.</param>
        /// <param name="connectionString">The SQLite database connection string.</param>
        public DbSql(string machineName, string connectionString)
        {
            MachineName = machineName;
            ConnectionString = connectionString;
        }

        /// <summary>
        /// Reads upload-ready rows from the SQLite database and converts them into
        /// <see cref="MaskineDato"/> objects.
        /// </summary>
        /// <returns>
        /// A list of valid machine data entries whose <c>maskineNavn</c> and <c>dato</c>
        /// values are not empty. Returns an empty list if the operation fails.
        /// </returns>
        /// <remarks>
        /// The method currently selects up to 600 rows where <c>uploaded = 0</c>.
        /// Invalid records are filtered out before returning the result set.
        /// Any exception is logged to the local <c>log.txt</c> file.
        /// </remarks>
        public List<MaskineDato> GetDataSqlite(string dayTime, string nightTime)
        {
            List<MaskineDato> maskineDatos = new List<MaskineDato>();
            DateTime now = new DateTime();

            // Setting time for running a full select on the sqlite db
            TimeSpan start = new TimeSpan(23, 30, 0);
            TimeSpan end = new TimeSpan(04, 30, 0);
            TimeSpan startRead = simpelFunctions.ReadTimeFromTextFile("settings.txt", 9);
            TimeSpan endRead = simpelFunctions.ReadTimeFromTextFile("settings.txt", 10);


            if (startRead.Hours == 0 & startRead.Minutes == 0)
            {
                startRead = start;
            }
            if (endRead.Hours == 0 & endRead.Minutes == 0)
            {
                endRead = end;
            }

            int turn = 1;

            try
            {
                using (var connection = new SqliteConnection(ConnectionString))
                {
                    // Open the connection to the SQLite database
                    connection.Open();

                    // Create a command to select data from the SQLite database
                    var command = connection.CreateCommand();

                    if (now.TimeOfDay > startRead && now.TimeOfDay < endRead)
                    {
                        command.CommandText = @"SELECT * FROM maskine WHERE uploaded = 0 LIMIT @nighttime;";
                        command.Parameters.AddWithValue("@nighttime", nightTime);
                    }
                    else
                    {
                        command.CommandText = @"SELECT * FROM maskine WHERE uploaded = 0 LIMIT @daytime;";
                        command.Parameters.AddWithValue("@daytime", dayTime);
                    }

                    turn = 0;

                    using (SqliteDataReader reader = command.ExecuteReader())
                    {
                        // Read the data from the SQLite database and store it in a list of MaskineDato objects
                        while (reader.Read())
                        {
                            // Create a new MaskineDato object and add it to the list
                            maskineDatos.Add(
                                new MaskineDato
                                {
                                    maskineNavn = reader["maskineNavn"].ToString() ?? "",// if the value is null, set it to an empty string  
                                    dato = reader["dato"].ToString() ?? "",
                                    weightResult = decimal.TryParse(reader["weightResult"].ToString(), out decimal weightResultValue) ? weightResultValue : 0, // if the value is null or cannot be parsed, set it to 0
                                    lowerLimit = decimal.TryParse(reader["lowerLimit"].ToString(), out decimal lowerLimitValue) ? lowerLimitValue : 0,
                                    paintTarget = decimal.TryParse(reader["paintTarget"].ToString(), out decimal paintTargetValue) ? paintTargetValue : 0,
                                    upperLimit = decimal.TryParse(reader["upperLimit"].ToString(), out decimal upperLimitValue) ? upperLimitValue : 0,
                                    weight11 = decimal.TryParse(reader["weight11"].ToString(), out decimal weight11Value) ? weight11Value : 0,
                                    weight12 = decimal.TryParse(reader["weight12"].ToString(), out decimal weight12Value) ? weight12Value : 0,
                                    weightSum11_12 = decimal.TryParse(reader["weightSum11_12"].ToString(), out decimal weightSum11_12Value) ? weightSum11_12Value : 0,
                                    weight21 = decimal.TryParse(reader["weight21"].ToString(), out decimal weight21Value) ? weight21Value : 0,
                                    weight22 = decimal.TryParse(reader["weight22"].ToString(), out decimal weight22Value) ? weight22Value : 0,
                                    weightSum21_22 = decimal.TryParse(reader["weightSum21_22"].ToString(), out decimal weightSum21_22Value) ? weightSum21_22Value : 0
                                }
                            );

                            //If data is read from the sqlite database but the machine name is empty                           
                            if (maskineDatos.Count > 0 && maskineDatos[turn].maskineNavn == "")
                            {
                                maskineDatos.RemoveAt(turn);
                            }
                            else if (maskineDatos.Count > 0 && maskineDatos[turn].dato == "")
                            {
                                maskineDatos.RemoveAt(turn); // Remove the MaskineDato object from the list if the date is empty
                            }

                            turn++;
                        }
                    }
                }
                return maskineDatos;
            }
            catch (Exception ex)
            {
                using (StreamWriter w = File.AppendText(failLog))
                {
                    simpelFunctions.Log("Error reading data from SQLite database: " + ex.Message, w);
                }
            }
            return maskineDatos;
        }

        /// <summary>
        /// Deletes historical SQLite records older than the configured retention period.
        /// </summary>
        /// <param name="daysToSave">
        /// The number of days of recent data to keep. The method converts this value to
        /// a negative offset before calculating the cutoff date.
        /// </param>
        /// <remarks>
        /// The method finds the latest uploaded date, subtracts the retention window,
        /// and removes all rows between the first uploaded record and the calculated cutoff.
        /// Failures are written to <c>log.txt</c>.
        /// </remarks>
        public void DeleteFromSqlite(int daysToSave)
        {
            DateTime dateValue;
            string dateValueString = "";
            int first = 0;
            int later = 0;

            try
            {
                using (var connection = new SqliteConnection(ConnectionString))
                {
                    connection.Open();

                    var command = connection.CreateCommand();
                    // First get the date of the last uploaded
                    command.CommandText = @"SELECT dato FROM maskine WHERE uploaded = 1 ORDER BY v_id DESC LIMIT 1;";
                    using (SqliteDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read()) { dateValueString = (string)reader["dato"]; }
                    }

                    // Convert the dato string to a DateTime
                    dateValue = Convert.ToDateTime(dateValueString, System.Globalization.CultureInfo.GetCultureInfo("en-US"));

                    daysToSave *= -1; //Turn the days to a negative number for the datetime object
                    // Deduction an set number of days
                    dateValue = dateValue.AddDays(daysToSave);

                    // Getting the v_id for last dateTime where it is to be deleted
                    command.CommandText = @"SELECT v_id FROM maskine WHERE dato = '" + dateValue.ToString() + "';";
                    using (SqliteDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read()) { int.TryParse(reader["v_id"].ToString(), out later); }
                    }

                    // Getting the v_id for the first post in the table
                    command.CommandText = @"SELECT v_id FROM maskine WHERE uploaded = 1 ORDER BY v_id ASC LIMIT 1;";
                    using (SqliteDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read()) { int.TryParse(reader["v_id"].ToString(), out first); }
                    }

                    // Deleting the chosen post in the table
                    command.CommandText = @"DELETE FROM maskine WHERE v_id BETWEEN " + first + " AND " + later + " ;";
                    command.ExecuteNonQuery(); // Execute the command to delete in the SQLite database    
                }
            }
            catch (Exception ex)
            {
                using (StreamWriter w = File.AppendText(failLog))
                {
                    simpelFunctions.Log("Error updating data: " + ex.Message, w);
                }
            }

        }

        /// <summary>
        /// Checks whether the specified table exists in the SQL Server database.
        /// </summary>
        /// <param name="tableName">The name of the table to check.</param>
        /// <returns>
        /// <c>1</c> if the table exists; <c>0</c> if it does not exist or could not be determined.
        /// </returns>
        public int IsTableSql(string tableName)
        {
            string connectionString = "Server=tcp:" + db.DataSource + ",1433;Database=" + db.InitialCatalog + ";User ID=" + db.UserID + ";Password=" + db.Password + ";Trusted_Connection=False;Encrypt=True";
            string result = "";
            try
            {
                SqlCommand cmd = new SqlCommand("IF OBJECT_ID('" + tableName + "', 'U') IS NOT NULL " +
                        "BEGIN " +
                        "SELECT 'Table exists!' " +
                        "END " +
                        "ELSE " +
                        "BEGIN " +
                        "SELECT 'Table does not exist.'" +
                        "END");
                using (var connecAtion = new SqlConnection(connectionString))
                {
                    connecAtion.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                            result = reader.ToString();
                    }
                    if (result == "Table exists")
                    {
                        return 1;
                    }
                    else
                    {
                        return 0;
                    }


                }
            }
            catch (Exception ex)
            {
                using (StreamWriter w = File.AppendText(failLog))
                {
                    simpelFunctions.Log("Error couldn't find table in SQL Server: " + ex.Message, w);
                }
                return 3;
            }

        }

        public bool CreateSqlTable(string tableName)
        {

            string connectionString = "Server=tcp:" + db.DataSource + ",1433;Database=" + db.InitialCatalog + ";User ID=" + db.UserID + ";Password=" + db.Password + ";Trusted_Connection=False;Encrypt=True";
            try
            {
                using (var connecAtion = new SqlConnection(connectionString))
                {
                    // Open the connection to the SQL Server database
                    connecAtion.Open();
                    // Create a command to create the table into the SQL Server database
                    var commandA = connecAtion.CreateCommand();
                    commandA.CommandText = @"CREATE TABLE  " + tableName + " (v_id INTEGER IDENTITY(1,1) NOT NULL PRIMARY KEY " +
                        ",maskineNavn varchar(18) NOT NULL,dato varchar(16) NOT NULL, weightResult decimal(12,2),lowerLimit decimal(12,2), paintTarget decimal(12,2)," +
                        " upperLimit decimal(12,2), weight11 decimal(12,2), weight12 decimal(12,2), weightSum11_12 decimal(12,2), weight21 decimal(12,2),weight22 decimal(12,2)," +
                        " weightSum21_22 decimal(12,2));";
                    commandA.ExecuteNonQuery();
                    return true;
                }
            }
            catch (Exception ex)
            {
                using (StreamWriter w = File.AppendText(failLog))
                {
                    simpelFunctions.Log("Error inserting tabel into SQL Server: " + ex.Message, w);
                }
                return false;
            }

        }
        /// <summary>
        /// Inserts a collection of <see cref="MaskineDato"/> records into a SQL Server table.
        /// </summary>
        /// <param name="maskineDatos">The records to write to SQL Server.</param>
        /// <param name="tablename">The target database table name.</param>
        /// <returns>
        /// <c>true</c> if all records were inserted successfully; otherwise <c>false</c>.
        /// </returns>
        /// <remarks>
        /// Each record is inserted with parameters to avoid SQL injection and then the
        /// corresponding SQLite row is marked as uploaded. Errors are logged to the file
        /// specified by <c>failLog</c>.
        /// </remarks>
        public bool InsertIntoSqlServer(List<MaskineDato> maskineDatos, string tablename)
        {

            string connectionString = "Server=tcp:" + db.DataSource + ",1433;Database=" + db.InitialCatalog + ";User ID=" + db.UserID + ";Password=" + db.Password + ";Trusted_Connection=False;Encrypt=True";

            try
            {
                // Create a connection to the SQL Server database
                using (var connecAtion = new SqlConnection(connectionString))
                {
                    // Open the connection to the SQL Server database
                    connecAtion.Open();
                    // Create a command to insert the data into the SQL Server database
                    var commandA = connecAtion.CreateCommand();

                    // Insert the data into the SQL Server database
                    foreach (var maskineDato in maskineDatos)
                    {
                        commandA.CommandText = @"INSERT INTO " + tablename + " (maskineNavn, dato, weightResult, lowerLimit, paintTarget, upperLimit, weight11, weight12, weightSum11_12, weight21, weight22, " +
                            "weightSum21_22) VALUES (@maskineNavn, @dato, @weightResult, @lowerLimit, @paintTarget, @upperLimit, @weight11, @weight12, @weightSum11_12, @weight21, @weight22, " +
                            "@weightSum21_22);";
                        commandA.Parameters.Add("@maskineNavn", SqlDbType.VarChar, 12).Value = maskineDato.maskineNavn;
                        commandA.Parameters.Add("@dato", SqlDbType.VarChar, 18).Value = maskineDato.dato;
                        commandA.Parameters.Add("@weightResult", SqlDbType.Decimal).Value = (decimal)maskineDato.weightResult;
                        commandA.Parameters.Add("@lowerLimit", SqlDbType.Decimal).Value = (decimal)maskineDato.lowerLimit;
                        commandA.Parameters.Add("@paintTarget", SqlDbType.Decimal).Value = (decimal)maskineDato.paintTarget;
                        commandA.Parameters.Add("@upperLimit", SqlDbType.Decimal).Value = (decimal)maskineDato.upperLimit;
                        commandA.Parameters.Add("@weight11", SqlDbType.Decimal).Value = (decimal)maskineDato.weight11;
                        commandA.Parameters.Add("@weight12", SqlDbType.Decimal).Value = (decimal)maskineDato.weight12;
                        commandA.Parameters.Add("@weightSum11_12", SqlDbType.Decimal).Value = (decimal)maskineDato.weightSum11_12;
                        commandA.Parameters.Add("@weight21", SqlDbType.Decimal).Value = (decimal)maskineDato.weight21;
                        commandA.Parameters.Add("@weight22", SqlDbType.Decimal).Value = (decimal)maskineDato.weight22;
                        commandA.Parameters.Add("@weightSum21_22", SqlDbType.Decimal).Value = (decimal)maskineDato.weightSum21_22;
                        commandA.ExecuteNonQuery();

                        commandA.Parameters.Clear(); // Clear the parameters for the next iteration 

                        if (UpdateSqlite(maskineDato.dato))
                        {
                            continue;
                        }
                        else
                        {
                            break;
                        }
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                using (StreamWriter w = File.AppendText(failLog))
                {
                    simpelFunctions.Log("Error inserting data into SQL Server: " + ex.Message, w);
                }
            }
            return false;
        }

        // Updates 
        /// <summary>
        /// Marks matching SQLite machine records as uploaded after their data has been inserted into SQL Server.
        /// </summary>
        /// <param name="dato">The date value used to identify the records that were uploaded.</param>
        /// <returns>
        /// <see langword="true"/> when the SQLite records were updated successfully; otherwise, <see langword="false"/>.
        /// </returns>
        public bool UpdateSqlite(string dato)
        {
            try
            {
                using (var connectionB = new SqliteConnection(ConnectionString))
                {
                    connectionB.Open();
                    var commandB = connectionB.CreateCommand(); // Create a command to update the uploaded column in the SQLite database
                    commandB.CommandText = @"UPDATE maskine SET uploaded = 1 WHERE dato = @dato;"; // Update the uploaded column in the SQLite database to 1 for the rows that have been inserted into the SQL Server database
                    commandB.Parameters.Add("@dato", (SqliteType)SqlDbType.DateTime).Value = dato;
                    commandB.ExecuteNonQuery(); // Execute the command to update the uploaded column in the SQLite database
                    commandB.Parameters.Clear(); // Clear the parameters for the next iteration
                    return true;
                }
            }
            catch (Exception ex)
            {
                using (StreamWriter w = File.AppendText(failLog))
                {
                    simpelFunctions.Log("Error updating data: " + ex.Message, w);
                    return false;
                }
            }
        }
    }
}
