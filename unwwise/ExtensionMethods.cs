using System.Text;

namespace Program
{
    internal static class ExtensionMethods
    {
        internal static void Skip(this BinaryReader reader, int count)
        {
            reader.BaseStream.Skip(count);
        }

        internal static void Skip(this Stream stream, int count)
        {
            stream.Seek(count, SeekOrigin.Current);
        }

        public static byte[] ToArray(this Stream input)
        {
            using (MemoryStream ms = new MemoryStream())
            {
                input.CopyTo(ms);
                return ms.ToArray();
            }
        }

        internal static void WriteZeros(this BinaryWriter writer, int count)
        {
            byte[] zeros = new byte[count];
            writer.Write(zeros);
        }

        internal static string ReadString(this BinaryReader binaryReader, int count)
        {
            return new string(binaryReader.ReadChars(count));
        }

        internal static string ReadNullTerminatedString(this BinaryReader reader)
        {
            StringBuilder builder = new StringBuilder();
            char nextCharacter;
            while ((nextCharacter = reader.ReadChar()) != 0)
            {
                builder.Append(nextCharacter);
            }
            return builder.ToString();
        }

        internal static void WriteNullTerminatedString(this BinaryWriter writer, string text)
        {
            byte[] data = Encoding.Default.GetBytes(text + '\0');
            writer.Write(data, 0, data.Length);
        }

        internal static void AlignRead(this Stream input, int alignment)
        {
            long alignmentRequired = input.Position%alignment;
            if (alignmentRequired > 0)
                input.Position += alignment - alignmentRequired;
        }

        internal static void AlignWrite(this Stream output, int alignment, byte data)
        {
            long alignmentRequired = output.Position%alignment;
            if (alignmentRequired > 0)
            {
                byte[] alignmentBytes = Enumerable.Repeat(data, (int) (alignment - alignmentRequired)).ToArray();
                output.Write(alignmentBytes, 0, alignmentBytes.Length);
            }
        }
        public class BEBinaryReader : BinaryReader { 
            public BEBinaryReader(System.IO.Stream stream)  : base(stream) { }
            public BEBinaryReader(System.IO.Stream stream, Encoding encoding, bool keepOpen)  : base(stream) { }

            public override Int16 ReadInt16()
            {
                var data = base.ReadBytes(2);
                Array.Reverse(data);
                return BitConverter.ToInt16(data, 0);
            }

            public override UInt16 ReadUInt16()
            {
                var data = base.ReadBytes(2);
                Array.Reverse(data);
                return BitConverter.ToUInt16(data, 0);
            }

            public override int ReadInt32()
            {
                var data = base.ReadBytes(4);
                Array.Reverse(data);
                return BitConverter.ToInt32(data, 0);
            }

            public override UInt32 ReadUInt32()
            {
                var data = base.ReadBytes(4);
                Array.Reverse(data);
                return BitConverter.ToUInt32(data, 0);
            }

            public override Int64 ReadInt64()
            {
                var data = base.ReadBytes(8);
                Array.Reverse(data);
                return BitConverter.ToInt64(data, 0);
            }

            public override UInt64 ReadUInt64()
            {
                var data = base.ReadBytes(8);
                Array.Reverse(data);
                return BitConverter.ToUInt64(data, 0);
            }

            public override float ReadSingle()
            {
                var data = base.ReadBytes(4);
                Array.Reverse(data);
                return BitConverter.ToSingle(data, 0);
            }

            public override double ReadDouble()
            {
                var data = base.ReadBytes(8);
                Array.Reverse(data);
                return BitConverter.ToDouble(data, 0);
            }
        }

        public class BEBinaryWriter : BinaryWriter
        {
            public BEBinaryWriter(System.IO.Stream stream)  : base(stream) { }
            public BEBinaryWriter(System.IO.Stream stream, Encoding encoding, bool leaveOpen)  : base(stream) { }
            
            public override void Write(Int16 value)
            {
                var data = BitConverter.GetBytes(value);
                Array.Reverse(data);
                base.Write(data);
            }
            public override void Write(UInt16 value)
            {
                var data = BitConverter.GetBytes(value);
                Array.Reverse(data);
                base.Write(data);
            }
            public override void Write(Int32 value)
            {
                var data = BitConverter.GetBytes(value);
                Array.Reverse(data);
                base.Write(data);
            }
            public override void Write(UInt32 value)
            {
                var data = BitConverter.GetBytes(value);
                Array.Reverse(data);
                base.Write(data);
            }
            public override void Write(Int64 value)
            {
                var data = BitConverter.GetBytes(value);
                Array.Reverse(data);
                base.Write(data);
            }
            public override void Write(UInt64 value)
            {
                var data = BitConverter.GetBytes(value);
                Array.Reverse(data);
                base.Write(data);
            }
            public override void Write(float value)
            {
                var data = BitConverter.GetBytes(value);
                Array.Reverse(data);
                base.Write(data);
            }
            public override void Write(double value)
            {
                var data = BitConverter.GetBytes(value);
                Array.Reverse(data);
                base.Write(data);
            }
        }

        internal static void Log(string line)
        {
#if DEBUG
            Console.WriteLine(line);
#endif       
        }
    }
}
