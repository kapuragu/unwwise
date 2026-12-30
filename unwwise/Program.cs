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

    private static bool isFeedback = false;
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
                    //ExtensionMethods.Log(BankHeaderSig.ToString());
                    
                    var version = reader.ReadUInt32();//0x88
                    if (version != Version)
                    {
                        ExtensionMethods.Log("Wrong version");
                        //return;
                    }

                    var soundBankId = reader.ReadUInt32();AddHash(soundBankId);//DUMP
                    reader.Skip(0x4);
                    var isFeedbackPresent = reader.ReadUInt32();
                    isFeedback = ((isFeedbackPresent & 1) != 0);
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
                                break;
                            case ObjectType.Sound:
                                AddHash(objectId);
                                ReadSourceInfo(reader);
                                ReadSoundStructure(reader);
                                break;
                            case ObjectType.EventAction:
                                var actionType = reader.ReadUInt16();
                                var actionKind = actionType >> 8;
                                reader.Skip(0x4+0x1);
                                var additionalParameterCount = reader.ReadByte();
                                reader.Skip(additionalParameterCount+(0x4*additionalParameterCount));
                                var randomCount = reader.ReadByte();
                                reader.Skip(randomCount+(0x8*randomCount));

                                if (actionKind < 0xF
                                    ||actionKind==0x13
                                    ||actionKind==0x20
                                    ||actionKind==0x30)
                                {
                                    reader.Skip(0x1);
                                }
                                if (actionKind==0x12
                                    ||actionKind==0x19)
                                {
                                    var stateGroupId = reader.ReadUInt32();AddHash(stateGroupId);
                                    var stateId = reader.ReadUInt32();AddHash(stateId);
                                }
                                if ((actionKind >= 8
                                     && actionKind <= 0xF)
                                    ||actionKind==0x13
                                    ||actionKind==0x14
                                    ||actionKind==0x20
                                    ||actionKind==0x30)
                                {
                                    reader.Skip(0x1+(0x4*3));
                                }
                                if (actionKind==0x1A
                                    ||actionKind==0x1B)
                                {
                                    reader.Skip(0x1+0x1);
                                }
                                if (actionKind==0x1E)
                                {
                                    reader.Skip(0x1+(0x4*3)+0x1);
                                }
                                if (actionKind==4||actionKind==5)
                                {
                                    reader.Skip(0x4);
                                }
                                if (actionKind<=3
                                    ||actionKind==6
                                    ||actionKind==7
                                    ||actionKind==0x13
                                    ||(actionKind >= 8
                                     && actionKind <= 0xF)
                                    ||actionKind==0x1A
                                    ||actionKind==0x1B
                                    ||actionKind==0x1E)
                                {
                                    var exceptionsCount = reader.ReadUInt32();
                                    reader.Skip((int)((0x4 + 0x1)*exceptionsCount));
                                }
                                break;
                            case ObjectType.Event://Name only
                                AddHash(objectId);
                                break;
                            case ObjectType.SequenceContainer:
                                AddHash(objectId);
                                ReadSoundStructure(reader);
                                break;
                            case ObjectType.SwitchContainer:
                                AddHash(objectId);
                                ReadSoundStructure(reader);
                                reader.Skip(0x4);
                                var groupName = reader.ReadUInt32(); AddHash(groupName);
                                var defaultStateName = reader.ReadUInt32(); AddHash(defaultStateName);
                                reader.Skip(0x1);
                                var childrensCount = reader.ReadUInt32();
                                reader.Skip((int)(0x4*childrensCount));
                                var stateCount = reader.ReadUInt32();
                                for (int j = 0; j < stateCount; j++)
                                {
                                    var stateId = reader.ReadUInt32(); AddHash(stateId);
                                    var objectsCount = reader.ReadUInt32();
                                    reader.Skip((int)(0x4*objectsCount));
                                }
                                break;
                            case ObjectType.ActorMixer:
                                AddHash(objectId);
                                ReadSoundStructure(reader);
                                break;
                            case ObjectType.AudioBus:
                                AddHash(objectId);
                                reader.Skip(0x4);
                                //additional parameters
                                var additionalParametersCount = reader.ReadByte();
                                reader.Skip(additionalParametersCount + (0x4 * additionalParametersCount));
                                reader.Skip(0x1*2);//positioning/panner
                                reader.Skip(0x1+0x1+0x2+0x1);//Advanced_Settings_AudioBus
                                reader.Skip(0x4);//Channel_Configuration
                                reader.Skip(0x1+0x1);//HDR
                                //Auto_Ducking
                                reader.Skip(0x4*2);
                                var busCount = reader.ReadUInt32();
                                reader.Skip((int)((0x4 * 4 + (0x1 + 0x1))*busCount));

                                ReadEffects(reader);
                                ReadRtpc(reader);
                                ReadStates(reader);
                                break;
                            case ObjectType.BlendContainer:
                                AddHash(objectId);
                                ReadSoundStructure(reader);
                                break;
                            case ObjectType.DialogueEvent:
                                AddHash(objectId);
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
                            case ObjectType.MotionFX:
                                var sourcesCount = reader.ReadUInt32();
                                for (int j = 0; j < sourcesCount; j++)
                                {
                                    reader.Skip((0x2 * 2)+0x4);
                                    ReadSourceInfo(reader);
                                }
                                ReadSoundStructure(reader);
                                break;
                            case ObjectType.MusicSegment:
                                AddHash(objectId);
                                ReadSoundStructure(reader);
                                break;
                            case ObjectType.MusicTrack:
                                AddHash(objectId);
                                var sourceCount = reader.ReadUInt32();
                                for (int j = 0; j < sourceCount; j++)
                                {
                                    ReadSourceInfo(reader);
                                }
                                var trackSrcCounter = reader.ReadUInt32();
                                if (trackSrcCounter > 0)
                                {
                                    for (int j = 0; j < trackSrcCounter; j++)
                                    {
                                        reader.Skip(0x4+0x4);
                                        reader.Skip(0x8*4);
                                    }
                                    reader.Skip(0x4);//numOfSubTracks
                                    var clipCount = reader.ReadUInt32();
                                    for (int k = 0; k < clipCount; k++)
                                    {
                                        reader.Skip(0x4+0x4);
                                        var arraySize = reader.ReadUInt32();
                                        reader.Skip((int)((0x4*3)*arraySize));
                                    }
                                }
                                ReadSoundStructure(reader);
                                break;
                            case ObjectType.MusicSwitchContainer:
                                AddHash(objectId);
                                ReadSoundStructure(reader);
                                ReadMusicNodeParams(reader);
                                ReadTransitions(reader);
                                reader.Skip(0x1);
                                var stateGroupCount = reader.ReadUInt32();;
                                for (int j = 0; j < stateGroupCount; j++)
                                {
                                    var stateGroupId = reader.ReadUInt32();AddHash((stateGroupId));
                                }
                                reader.Skip((int)stateGroupCount);
                                var decisionSize = reader.ReadUInt32();
                                reader.Skip(0x1);
                                var decisionCount = decisionSize / 12;
                                for (int j = 0; j < decisionCount; j++)
                                {
                                    var key = reader.ReadUInt32();AddHash(key);
                                    reader.Skip(0x4*2);
                                }
                                
                                break;
                            case ObjectType.MusicPlaylistContainer:
                                AddHash(objectId);
                                ReadSoundStructure(reader);
                                ReadMusicNodeParams(reader);
                                ReadTransitions(reader);
                                break;
                            case ObjectType.AuxillaryBus:
                                AddHash(objectId);
                                reader.Skip(0x4);
                                //additional parameters
                                var additionalParametersCountt = reader.ReadByte();
                                reader.Skip(additionalParametersCountt + (0x4 * additionalParametersCountt));
                                reader.Skip(0x1*2);//positioning/panner
                                reader.Skip(0x1*2);//override_parent_channel_configuration
                                reader.Skip(0x2+0x1+0x4);
                                reader.Skip(0x1+0x1);//HDR
                                //Auto_Ducking
                                reader.Skip(0x4*2);
                                var bbusCount = reader.ReadUInt32();
                                reader.Skip((int)((0x4 * 4 + (0x1 + 0x1))*bbusCount));

                                ReadEffects(reader);
                                ReadRtpc(reader);
                                ReadStates(reader);
                                
                                break;
                            case ObjectType.Attenuation:
                                AddHash(objectId);
                                var coneAttenuation = reader.ReadBoolean();
                                if (coneAttenuation)
                                {
                                    reader.Skip(0x4*4);
                                }
                                reader.Skip(0x1);
                                var AuxiliarySendVolumesGameDefined = reader.ReadSByte();
                                var AuxiliarySendVolumesUserDefined = reader.ReadSByte();
                                var LowPassFilter = reader.ReadSByte();
                                var Spread = reader.ReadSByte();
                                var OutputBusVolume = reader.ReadSByte();
                                var curveCount = 0;
                                if (OutputBusVolume > 0)
                                {
                                    curveCount++;
                                }
                                if (AuxiliarySendVolumesGameDefined > 0)
                                {
                                    curveCount++;
                                }
                                if (AuxiliarySendVolumesUserDefined > 0)
                                {
                                    curveCount++;
                                }
                                if (LowPassFilter > 0)
                                {
                                    curveCount++;
                                }
                                if (Spread > 0)
                                {
                                    curveCount++;
                                }

                                for (int j = 0; j < curveCount; j++)
                                {
                                    reader.Skip(0x1);
                                    var pointCount = reader.ReadUInt16();
                                    reader.Skip((0x4 + 0x4 + 0x4) * pointCount);
                                }
                                ReadRtpc(reader);
                                
                                break;
                            case ObjectType.MotionBus:
                            case ObjectType.Effect:
                            case ObjectType.Custom:
                                AddHash(objectId);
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

    private static void ReadSourceInfo(BinaryReader reader)
    {
        var pluginId = reader.ReadUInt32();
        var isStream = reader.ReadUInt32();
        reader.Skip(0x4+0x4);
        if (isStream != 1)
        {
            reader.Skip(0x4*2);
        }
        reader.Skip(0x1);
        byte pluginIDFlag15 = (byte)(pluginId & 0xF);
        if (pluginIDFlag15 == 5 || pluginIDFlag15 == 2)
        {
            reader.Skip(0x4);
        }
    }

    private static void ReadSoundStructure(BinaryReader reader)
    {
        reader.Skip(0x1);
        //effects
        ReadEffects(reader);
        reader.Skip(0x4*2);//output bus and parent
        reader.Skip(0x1*2);//playback priority override
        //additional parameters
        var additionalParametersCount = reader.ReadByte();
        reader.Skip(additionalParametersCount + (0x4 * additionalParametersCount));
        //randomizer
        var randomizerCount = reader.ReadByte();
        reader.Skip((0x1 * randomizerCount) + ((0x4 * 2) * randomizerCount));
        //positioning
        var posBits = reader.ReadByte();
        if ((posBits & 1) != 0)
        {
            var has_2d = reader.ReadBoolean();
            var has_3d = reader.ReadBoolean();
            if (has_2d) {reader.Skip(0x1);}
            if (has_3d)
            {
                var positionSourceType = reader.ReadUInt32();
                reader.Skip(0x4+0x1);
                if ((positionSourceType & 3) == 1) { reader.Skip(0x1); }
                else if (positionSourceType == 0)
                {
                    reader.Skip(0x4+0x1+0x4+0x1);
                    var numOfPositions = reader.ReadUInt32();
                    reader.Skip((int)((0x4 * 4)*numOfPositions));
                    var item_count = reader.ReadUInt32();
                    reader.Skip((int)((0x4 * 2)*item_count));
                    reader.Skip((int)((0x4 * 2)*item_count));
                }
            }
        }
        //general settings
        reader.Skip(0x1*3);
        var isUserDefinedAuxillarySends = reader.ReadBoolean();
        if (isUserDefinedAuxillarySends)
            reader.Skip(0x4*4);
        //advanced settings
        reader.Skip(0x1);//overrideParentSettingsForVirtualVoiceSection
        reader.Skip(0x1+0x1+0x2+0x1);//Playback_limit
        reader.Skip(0x1);//Virtual_voice
        reader.Skip(0x1*6);//override
        ReadStates(reader);

        ReadRtpc(reader);
        //bank feedback id
        if (isFeedback)
            reader.Skip(0x4);
    }
    private static void ReadEffects(BinaryReader reader)
    {
        var effectsCount = reader.ReadByte();
        if (effectsCount>0)
            reader.Skip(0x1);
        reader.Skip((0x1 + 0x4 + 0x1 + 0x1)*effectsCount);
    }

    private static void ReadStates(BinaryReader reader)
    {
        //states (the good stuff)
        var stateGroupCount = reader.ReadUInt32();
        for (int i = 0; i < stateGroupCount; i++)
        {
            var stateGroupId = reader.ReadUInt32();AddHash(stateGroupId);//DUMP
            reader.Skip(0x1);
            var stateCount = reader.ReadUInt16();
            for (int j = 0; j < stateCount; j++)
            {
                var stateId = reader.ReadUInt32();AddHash(stateId);//DUMP
                reader.Skip(0x4);
            }
            
        }
    }

    private static void ReadRtpc(BinaryReader reader)
    {
        var rtpcCount = reader.ReadUInt16();
        for (int i = 0; i < rtpcCount; i++)
        {
            reader.Skip(0x4*3);
            reader.Skip(0x1);
            var numOfPoints = reader.ReadUInt16();
            reader.Skip(((0x4 * 2) + 0x4)*numOfPoints);
        }
    }

    private static void ReadMusicNodeParams(BinaryReader reader)
    {
        var childrenCount = reader.ReadUInt32();
        reader.Skip((int)(0x4*childrenCount));
        reader.Skip(0x8*2+0x4+(0x1*3));
        var stingersCount = reader.ReadUInt32();
        reader.Skip((int)((0x4 * 6)*stingersCount));
    }

    private static void ReadTransitions(BinaryReader reader)
    {
        var transCount = reader.ReadUInt32();
        for (int i = 0; i < transCount; i++)
        {
            var sourceCount = reader.ReadUInt32();
            reader.Skip((int)(0x4*sourceCount));
            var destCount = reader.ReadUInt32();
            reader.Skip((int)(0x4*destCount));
            reader.Skip((0x4 * 5)+0x1);
            reader.Skip((0x4 * 3));
            var custom_cue_filter_name_hash = reader.ReadUInt32();AddHash(custom_cue_filter_name_hash);
            reader.Skip(0x4+0x2+0x1+0x1);
            var allocateTransObject = reader.ReadBoolean();
            if (allocateTransObject)
            {
                reader.Skip(0x4*4);
                reader.Skip(0x4*3);
                reader.Skip(0x1*2);
            }
        }
        
    }
}