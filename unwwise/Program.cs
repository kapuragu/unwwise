using System.Reflection;
using System.Text;
using Program;

namespace unwwise;

class Program
{
    public static List<uint> Fnv132Hashes = new();
    public static string HashListName = "fnv132_dump.txt";
    static void Main(string[] args)
    {
        if (args.Length > 0)
        {
            var filepath = GetPathNearApp(HashListName);
            if (File.Exists(filepath))
            {
                using (var file = new StreamReader(path: filepath))
                {
                    string line;
                    while ((line = file.ReadLine()) != null)
                    {
                        if (uint.TryParse(line, out uint hash))
                        {
                            AddHash(hash);
                        }
                    }
                }
            }
            
            foreach (string arg in args)
            {
                if (File.Exists(arg))
                {
                    Read(arg);
                }
                else
                {
                    Console.WriteLine($"No file at {arg}");
                }
            }
            WriteHashList(HashListName);
        }
        else
        {
            Console.WriteLine("Feed me a stray cat");
        }
    }

    private static uint BankHeaderSig = 0x44484B42;
    private static uint StateManagerSig = 0x474D5453;
    private static uint DirectIndexSig = 0x58444944;
    private static uint HierarchySig = 0x43524948;
    private static uint EnvironsSig = 0x454E5653;
    private static uint StreamIdSig = 0x44495453;
    private static int HeaderSize = 0x20;
    private static int Version = 0x58;

    public enum ObjectType : byte
    {
        Settings=1,
        Sound=2,
        EventAction=3,
        Event=4,
        SequenceContainer=5,
        SwitchContainer=6,
        ActorMixer=7,
        AudioBus=8,
        BlendContainer=9,
        MusicSegment=10,
        MusicTrack=11,
        MusicSwitchContainer=12,
        MusicPlaylistContainer=13,
        Attenuation=14,
        DialogueEvent=15,
        MotionBus=16,
        MotionFX=17,
        Effect=18,
        Custom=19,
        AuxillaryBus=20,
    }
    private static void Read(string path)
    {
        using (FileStream input = new FileStream(path, FileMode.Open))
        {
            BinaryReader reader = new BinaryReader(input, Encoding.Default, true);
            while (reader.BaseStream.Position < reader.BaseStream.Length)
            {
                var sigBytes = BitConverter.ToUInt32(reader.ReadBytes(0x4));
                var size = reader.ReadUInt32();
                var startPos = reader.BaseStream.Position;
                if (sigBytes == BankHeaderSig)
                {
                    ExtensionMethods.Log(BankHeaderSig.ToString());
                    
                    var version = reader.ReadUInt32();//0x88
                    if (version != Version)
                    {
                        ExtensionMethods.Log("Wrong version");
                        return;
                    }

                    var soundBankId = reader.ReadUInt32();AddHash(soundBankId);//DUMP
                }
                else if (sigBytes == StateManagerSig)
                {
                    ExtensionMethods.Log(StateManagerSig.ToString());
                    
                    reader.Skip(0x6);
                    var stateGroupCount = reader.ReadUInt32();
                    for (uint i = 0; i < stateGroupCount; i++)
                    {
                        var stateGroupId = reader.ReadUInt32();AddHash(stateGroupId);//DUMP
                        reader.Skip(0x4);
                        var transitionTimeCount = reader.ReadUInt32();
                        for (uint j = 0; j < transitionTimeCount; j++)
                        {
                            var stateFromId = reader.ReadUInt32();AddHash(stateFromId);//DUMP
                            var stateToId = reader.ReadUInt32();AddHash(stateToId);//DUMP
                            reader.Skip(0x4);
                        }
                    }
                    var switchGroupCount = reader.ReadUInt32();
                    for (uint i = 0; i < switchGroupCount; i++)
                    {
                        var switchGroupId = reader.ReadUInt32();AddHash(switchGroupId);//DUMP
                        var gameParameterId = reader.ReadUInt32();AddHash(gameParameterId);//DUMP
                        var transitionTimeCount = reader.ReadUInt32();
                        for (uint j = 0; j < transitionTimeCount; j++)
                        {
                            reader.Skip(0x4);
                            var switchId = reader.ReadUInt32();AddHash(switchId);//DUMP
                            reader.Skip(0x4);
                        }
                    }
                    var gameParametersCount = reader.ReadUInt32();
                    for (uint i = 0; i < gameParametersCount; i++)
                    {
                        var gameParameterId = reader.ReadUInt32();AddHash(gameParameterId);//DUMP
                        reader.Skip(0x4);
                    }
                }
                else if (sigBytes == HierarchySig)
                {
                    ExtensionMethods.Log(HierarchySig.ToString());
                    var objectCount = reader.ReadUInt32();

                    for (uint i = 0; i < objectCount; i++)
                    {
                        ObjectType objectType = (ObjectType)reader.ReadByte();
                        var objSize = reader.ReadUInt32();
                        var objectStartPos = reader.BaseStream.Position;
                        var objectId = reader.ReadUInt32();//DUMP
                        
                        switch (objectType)
                        {
                            case ObjectType.Settings:
                            case ObjectType.Sound:
                            case ObjectType.EventAction:
                            case ObjectType.Effect:
                            case ObjectType.Custom:
                                //ExtensionMethods.Log($"Name of object type {objectType} not needed");
                                break;
                            case ObjectType.Event://Name only
                            case ObjectType.SequenceContainer:
                            case ObjectType.SwitchContainer:
                            case ObjectType.ActorMixer:
                            case ObjectType.AudioBus:
                            case ObjectType.BlendContainer:
                            case ObjectType.MusicSegment:
                            case ObjectType.MusicTrack:
                            case ObjectType.MusicSwitchContainer:
                            case ObjectType.MusicPlaylistContainer:
                            case ObjectType.Attenuation:
                            case ObjectType.MotionBus:
                            case ObjectType.MotionFX:
                            case ObjectType.AuxillaryBus:
                                AddHash(objectId);
                                break;
                            case ObjectType.DialogueEvent:
                                reader.Skip(0x1);
                                var argCount = reader.ReadUInt32();
                                for (int j = 0; j < argCount; j++)
                                {
                                    var argumentStateId = reader.ReadUInt32();AddHash(argumentStateId);//DUMP
                                }
                                reader.Skip((int)argCount);
                                reader.Skip(0x4+0x1+0x4+0x2);
                                var childrenCount = reader.ReadUInt16();
                                reader.Skip(0x4);
                                
                                int[] pathCollections = new int[childrenCount];
                                for (int j = 0; j < childrenCount; j++)
                                {
                                    var groupNameId = reader.ReadUInt32();AddHash(groupNameId);//DUMP
                                    reader.Skip(0x2);
                                    pathCollections[j] = reader.ReadUInt16();
                                    reader.Skip(0x4);
                                }

                                for (int j = 0; j < childrenCount; j++)
                                {
                                    for (int k = 0; k < pathCollections[j]; k++)
                                    {
                                        var stateNameId = reader.ReadUInt32();AddHash(stateNameId);//DUMP
                                        reader.Skip(0x4+0x4);
                                    }
                                }
                                
                                break;
                        }

                        reader.BaseStream.Position = objectStartPos;
                        reader.Skip((int)objSize);
                    }
                }
                else
                {
                    ExtensionMethods.Log($"Unknown section @{reader.BaseStream.Position}");
                }
                    
                reader.BaseStream.Position = startPos;
                reader.Skip((int)size);
            }
        }
    }
    private static string GetPathNearApp(string name)
    {
        return Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) + "/" + name;
    }

    private static void AddHash(uint hash)
    {
        if (hash>0)
        if (!Fnv132Hashes.Contains(hash))
        {
            Fnv132Hashes.Add(hash);
        };
    }
    private static void WriteHashList(string name)
    {
        Fnv132Hashes.Sort(); //Sort alphabetically for neatness
        var list = Fnv132Hashes.Distinct().ToList();
        var filepath = GetPathNearApp(name);
        foreach (var userString in list)
            using (var file = new StreamWriter(path: filepath, append: true))
                file.WriteLine(userString.ToString("d")); //Write them into the user dictionary
    }
}