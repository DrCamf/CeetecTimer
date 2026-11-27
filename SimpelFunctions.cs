using System.Net.NetworkInformation;

namespace CeetecTimer
{
    public class SimpelFunctions
    {
        public SimpelFunctions()
        {

        }

        /// <summary>
        /// Reads a specific line from a text file.
        /// </summary>
        /// <param name="filePath">The path to the text file.</param>
        /// <param name="lineNumber">The one-based line number to read.</param>
        /// <returns>
        /// The contents of the specified line, or an empty string if an error occurs.
        /// Returns <see langword="null"/> when the requested line is beyond the end of the file.
        /// </returns>
        public string ReadLineFromtextfile(string filePath, int lineNumber)
        {
            string text = "";
            try
            {
                using (var sr = new StreamReader(filePath))
                {
                    for (int i = 1; i <= lineNumber; i++) // Read lines until the specified line number is reached
                        text = sr.ReadLine();

                    return text;
                }
            }
            catch (Exception ex)
            {
                using (StreamWriter w = File.AppendText("log.txt"))
                {
                    Log("Error reading file: " + ex.Message, w);
                }
            }
            return text;
        }

        public TimeSpan ReadTimeFromTextFile(string filePath, int lineNumber)
        {
            TimeSpan time = new TimeSpan();
            int hour, minute, second;

            try
            {
                using (var sr = new StreamReader(filePath))
                {
                    string line = ReadLineFromtextfile(filePath, lineNumber);
                    string[] fields = new string[3];
                    while (line != null)
                    {
                        fields = line.Split(',');
                    }
                    if (fields.Length != 0)
                    {
                        hour = int.Parse(fields[0]);
                        minute = int.Parse(fields[1]);
                        second = int.Parse(fields[2]);
                        time = new TimeSpan(hour, minute, second);
                    }
                    else
                    {
                        return time;
                    }
                }
            }
            catch (Exception ex)
            {
                using (StreamWriter w = File.AppendText("log.txt"))
                {
                    Log("Error reading file: " + ex.Message, w);
                }
            }

            return time;
        }


        /// <summary>
        /// Writes a timestamped log entry and message to the specified text writer.
        /// </summary>
        /// <param name="logMessage">The message to write to the log.</param>
        /// <param name="w">The text writer that receives the log entry.</param>
        public void Log(string logMessage, TextWriter w)
        {
            w.Write("\r\nLog Entry : ");
            w.WriteLine($"{DateTime.Now.ToLongTimeString()} {DateTime.Now.ToLongDateString()}");
            w.WriteLine("  :");
            w.WriteLine($"  :{logMessage}");
            w.WriteLine("-------------------------------");
        }


        /// <summary>
        /// Checks whether an internet connection is available by pinging the host
        /// specified on the fourth line of <c>info.txt</c>.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if the host responds successfully; otherwise,
        /// <see langword="false"/>.
        /// </returns>
        public bool CheckForInternetConnection(string webadress)
        {
            try
            {
                Ping myPing = new Ping();
                string host = webadress;
                byte[] buffer = new byte[32]; // Create a buffer of 32 bytes to send with the ping
                int timeout = 1000; // Timeout in milliseconds
                PingOptions pingOptions = new PingOptions();
                PingReply reply = myPing.Send(host, timeout, buffer, pingOptions); // Send the ping and get the reply
                return (reply.Status == IPStatus.Success);
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Converts a Danish time-unit name to its equivalent duration in milliseconds.
        /// </summary>
        /// <param name="number">
        /// The time-unit name: <c>"sekunder"</c> for seconds, <c>"minutter"</c> for minutes,
        /// <c>"timer"</c> for hours, or <c>"dage"</c> for days.
        /// </param>
        /// <returns>
        /// The corresponding duration in milliseconds. Returns <c>60000</c> milliseconds
        /// when the specified unit is not recognized.
        /// </returns>
        public int ConvertToMillisecond(string number)
        {
            int temp = 0;

            switch (number)
            {
                case "sekunder" when number[0] == 's':
                    temp = 1000;
                    break;
                case "minutter" when number[0] == 'm':
                    temp = 60000;
                    break;
                case "timer" when number[0] == 't':
                    temp = 3600000;
                    break;
                case "dage" when number[0] == 'd':
                    temp = 86400000;
                    break;
                default:
                    temp = 60000; // Default to minutes if not specified
                    break;
            }

            return temp;
        }
    }
}
