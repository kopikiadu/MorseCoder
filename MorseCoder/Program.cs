using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System.Text;

namespace MorseCoder
{
    internal class Program
    {
        static void Main(string[] args)
        {
            Console.WriteLine("Morse code converter");
            string? input = null;
            do
            {
                Console.Write("Input string: ");
                input = Console.ReadLine();
            }
            while (input is null);
            short frequency = 700;
            do
            {
                Console.Write("Beep tone freuquency (Hz): ");
            }
            while (!short.TryParse(Console.ReadLine(), out frequency));
            int dotlength = 75;
            do
            {
                Console.Write("Dot length in milliseconds (a dash is 3 dot lengths): ");
            }
            while (!int.TryParse(Console.ReadLine(), out dotlength));
            WriteToFile(GetArrayFromString(input), frequency, dotlength);
        }
        //yoinked from https://stackoverflow.com/questions/203890/creating-sine-or-square-wave-in-c-sharp and edited a bit to output a byte array instead of playing the sound
        public static byte[] GetBeep(short frequency, int msDuration, short volume = 16383)
        {

            var mStrm = new MemoryStream();
            BinaryWriter writer = new BinaryWriter(mStrm);

            const double TAU = 2 * Math.PI;
            int formatChunkSize = 16;
            int headerSize = 8;
            short formatType = 1;
            short tracks = 1;
            int samplesPerSecond = 44100;
            short bitsPerSample = 16;
            short frameSize = (short)(tracks * ((bitsPerSample + 7) / 8));
            int bytesPerSecond = samplesPerSecond * frameSize;
            int waveSize = 4;
            int samples = (int)((decimal)samplesPerSecond * msDuration / 1000);
            int dataChunkSize = samples * frameSize;
            int fileSize = waveSize + headerSize + formatChunkSize + headerSize + dataChunkSize;
            // var encoding = new System.Text.UTF8Encoding();
            writer.Write(0x46464952); // = encoding.GetBytes("RIFF")
            writer.Write(fileSize);
            writer.Write(0x45564157); // = encoding.GetBytes("WAVE")
            writer.Write(0x20746D66); // = encoding.GetBytes("fmt ")
            writer.Write(formatChunkSize);
            writer.Write(formatType);
            writer.Write(tracks);
            writer.Write(samplesPerSecond);
            writer.Write(bytesPerSecond);
            writer.Write(frameSize);
            writer.Write(bitsPerSample);
            writer.Write(0x61746164); // = encoding.GetBytes("data")
            writer.Write(dataChunkSize);
            {
                double theta = frequency * TAU / samplesPerSecond;
                // 'volume' is UInt16 with range 0 thru Uint16.MaxValue ( = 65 535)
                // we need 'amp' to have the range of 0 thru Int16.MaxValue ( = 32 767)
                double amp = volume >> 2; // so we simply set amp = volume / 2
                for (int step = 0; step < samples; step++)
                {
                    short s = (short)(amp * Math.Sin(theta * step));
                    writer.Write(s);
                }
            }

            mStrm.Seek(0, SeekOrigin.Begin);
            byte[] result = mStrm.ToArray();
            writer.Close();
            mStrm.Close();
            return result;
        }

        private static void WriteToFile(sbyte[] signal, short frequency, int dotLengthMS)
        {
            //create hash for filename and directory
            int hash = signal.GetHashCode() * DateTime.Now.Microsecond;
            int totalLength = 0;
            Directory.CreateDirectory(Directory.GetCurrentDirectory() + $"\\{hash:X}\\");
            List<OffsetSampleProvider> samples = new();
            List<AudioFileReader> readers = new();
            List<string> filenames = new();
            // convert every positive number in signal to beep of the appropriate length
            foreach (sbyte b in signal)
            {
                // play only beeps and not silence
                if (b > 0)
                {
                    int bHash = b.GetHashCode() + totalLength;
                    var beepStream = new MemoryStream(GetBeep(frequency, dotLengthMS * b));
                    var fileStream = File.Create(Directory.GetCurrentDirectory() + $"\\{hash:X}\\{bHash}.wav");
                    beepStream.Seek(0, SeekOrigin.Begin);
                    beepStream.CopyTo(fileStream);
                    beepStream.Close();
                    fileStream.Close();
                    var reader = new AudioFileReader(Directory.GetCurrentDirectory() + $"\\{hash:X}\\{bHash}.wav");
                    //offset beep from start based on combined value of beeps and silences so far
                    OffsetSampleProvider offsetSample = new(reader)
                    {
                        DelayBy = TimeSpan.FromMilliseconds(totalLength * dotLengthMS)
                    };
                    readers.Add(reader);
                    samples.Add(offsetSample);
                    filenames.Add(Directory.GetCurrentDirectory() + $"\\{hash:X}\\{bHash}.wav");
                }
                // add current beep or silence to total length
                totalLength += Math.Abs(b);
            }
            // add 7 dot length silence so the last beep doesn't accidentally get cut off in playback
            samples[^1].LeadOut = TimeSpan.FromMilliseconds(7 * dotLengthMS);
            MixingSampleProvider mixer = new(samples);
            WaveFileWriter.CreateWaveFile16(Directory.GetCurrentDirectory() + $"\\{hash:X}.wav", mixer);
            // clean up files and directory
            readers.ForEach(x => x.Close());
            filenames.ForEach(File.Delete);
            Directory.Delete(Directory.GetCurrentDirectory() + $"\\{hash:X}\\");
        }
        // morse code lookup table
        private static Dictionary<char, sbyte[]> LookupTable = new Dictionary<char, sbyte[]>()
        {
            [' '] = [-7],
            ['a'] = [1, -1, 3],
            ['b'] = [3, -1, 1, -1, 1, -1, 1],
            ['c'] = [3, -1, 1, -1, 3, -1, 1],
            ['d'] = [3, -1, 1, -1, 1],
            ['e'] = [1],
            ['f'] = [1, -1, 1, -1, 3, -1, 1],
            ['g'] = [3, -1, 3, -1, 1],
            ['h'] = [1, -1, 1, -1, 1, -1, 1],
            ['i'] = [1, -1, 1],
            ['j'] = [1, -1, 3, -1, 3, -1, 3],
            ['k'] = [3, -1, 1, -1, 3],
            ['l'] = [1, -1, 3, -1, 1, -1, 1],
            ['m'] = [3, -1, 3],
            ['n'] = [3, -1, 1],
            ['o'] = [3, -1, 3, -1, 3],
            ['p'] = [1, -1, 3, -1, 3, -1, 1],
            ['q'] = [3, -1, 3, -1, 1, -1, 3],
            ['r'] = [1, -1, 3, -1, 1],
            ['s'] = [1, -1, 1, -1, 1],
            ['t'] = [3],
            ['u'] = [1, -1, 1, -1, 3],
            ['v'] = [1, -1, 1, -1, 1, -1, 3],
            ['w'] = [1, -1, 3, -1, 3],
            ['x'] = [3, -1, 1, -1, 1, -1, 3],
            ['y'] = [3, -1, 1, -1, 3, -1, 3],
            ['z'] = [3, -1, 3, -1, 1, -1, 1],
            ['0'] = [3, -1, 3, -1, 3, -1, 3, -1, 3],
            ['1'] = [1, -1, 3, -1, 3, -1, 3, -1, 3],
            ['2'] = [1, -1, 1, -1, 3, -1, 3, -1, 3],
            ['3'] = [1, -1, 1, -1, 1, -1, 3, -1, 3],
            ['4'] = [1, -1, 1, -1, 1, -1, 1, -1, 3],
            ['5'] = [1, -1, 1, -1, 1, -1, 1, -1, 1],
            ['6'] = [3, -1, 1, -1, 1, -1, 1, -1, 1],
            ['7'] = [3, -1, 3, -1, 1, -1, 1, -1, 1],
            ['8'] = [3, -1, 3, -1, 3, -1, 1, -1, 1],
            ['9'] = [3, -1, 3, -1, 3, -1, 3, -1, 1]
        };
        private static sbyte[] GetArrayFromString(string str)
        {
            // remove unsupported characters and convert to lowercase
            string processedString = "";
            str = RemoveDiacritics(str.Trim().ToLower());
            foreach (char c in str)
            {
                if (LookupTable.ContainsKey(c))
                    processedString += c;
            }
            // convert string to byte array according to the lookup table
            List<sbyte> outputWithoutSpaces = new();
            for (int i = 0; i < str.Length; i++)
            {
                try
                {
                    outputWithoutSpaces.AddRange(LookupTable[processedString[i]]);
                }
                catch { }
            }
            List<sbyte> output = new();
            for (int i = 0; i < outputWithoutSpaces.Count; i++)
            {
                if (output.Count != 0)
                {
                    // if last element was positive and the current one is negative
                    // or if last element was negative and the current one is positive add the current one
                    if ((output.Last() < 0 && outputWithoutSpaces[i] > 0) || (output.Last() > 0 && outputWithoutSpaces[i] < 0))
                        output.Add(outputWithoutSpaces[i]);
                    // if both are positive add a 3 width space and then the current element
                    else if (output.Last() > 0 && outputWithoutSpaces[i] > 0)
                    {
                        output.Add(-3);
                        output.Add(outputWithoutSpaces[i]);
                    }
                }
                else
                    output.Add(outputWithoutSpaces[i]);
            }
            //convert to array
            return [.. output];
        }
        private static string RemoveDiacritics(string str)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            byte[] tempBytes = Encoding.GetEncoding("ISO-8859-8").GetBytes(str);
            string asciiStr = Encoding.UTF8.GetString(tempBytes);
            return asciiStr;
        }
    }
}
