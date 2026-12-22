using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.IO;
using System.Web;

#if EXTERNAL_EDITOR
public class BotCitas : CPHInlineBase
#else
public class CPHInline
#endif
{
    private const string mDataStorageFilePath = "C://users//Public//StreamData//CitasStore.json";
   
    private List<string> mListCitas; 
    private Dictionary<string, int> mListHash; //me gustaria usar hashmap pero esta cuestion no lo soporta :( 

    private Random rng = new Random();
    private bool mDataLoaded = false;

    public void Init()
    {
        if (mDataLoaded)
        {
            return;
        }
        InitData();
    }

    public void Dispose()
    {
        mListCitas = null;
    }

    public bool Execute()
    {
        if (!mDataLoaded)
        {
            CPH.LogWarn("Data not loaded for Pole. Aborting");
            return true;
        }

        if (!CPH.TryGetArg("command", out string command))
        {
            CPH.LogWarn("Called method without passing argument '%command%'! Aborting...");
            return false;
        }

        if (!CPH.TryGetArg("user", out string user))
        {
            user = "AnonymousUser";
        }

        //Parse payload
        var payload = "";
        if (args.ContainsKey("rawInputUrlEncoded") && !string.IsNullOrEmpty(args["rawInputUrlEncoded"].ToString()))
        {
            payload = args["rawInputUrlEncoded"].ToString();
            CPH.LogDebug($"[rawInputUrlEncoded]: {payload}");
        }
        else if (args.ContainsKey("rawInput"))
        {
            var rawInput = args["rawInput"].ToString();
            payload = HttpUtility.UrlEncode(rawInput);
            CPH.LogDebug($"rawInput[]: {payload}");
        }
        else
        {
            // put your own logic here to grab your payload from your caller
            // then remove the LogWarn:
            CPH.LogWarn("Unable to get payload from caller! You have to do something...");
        }

        //Do the command
        string result = "";
        if (command == "!forward" || command == "!cita")
        {
            // Check if the incoming message is a reply
            if (!CPH.TryGetArg("isReply", out bool isReply) || !isReply)
            {
                return true;
            }

            // Get the text of the original message being replied to
            CPH.TryGetArg("reply.msgBody", out string repliedMessage);
            if (repliedMessage == "")
            {
                return true;
            }

            if (mListHash.ContainsKey(repliedMessage))
            {
                result = "Esa cita ya existe!";
            }
            else
            {
                result = AddCita(repliedMessage);
            }
        }

        if (command == "!citarandom" || command == "!dameforward")
        {
            result = GiveRandomCita();
        }


        //Return message. Try to answer by using the message id, if not just put it on chat
        if (CPH.TryGetArg("msgId", out string messageId))
        {
            CPH.TwitchReplyToMessage(result, messageId);
        }
        else
        {
            CPH.SendMessage(result);
        }

        return true;
    }

    private void InitData()
    {
        string text = File.ReadAllText(mDataStorageFilePath);
        mListCitas = JsonConvert.DeserializeObject<List<string>>(text);
        mListHash = new Dictionary<string, int>();
        foreach (string cita in mListCitas)
        {
            mListHash[cita] = 0;
        }

        
        mDataLoaded = true;
    }

    private string AddCita(string cita)
    {
        string shortDate = DateTime.Now.ToString("dd-MM-yyyy");
        mListCitas.Add(cita + " - "  + shortDate);
        mListHash[cita] = 0;
        SaveData();

        return "Se ha guardado la cita!";
    }


    private string GiveRandomCita()
    {
        int listLength = mListCitas.Count;
        if (listLength == 0){
            return "No hay citas en el bot!";
        }

        int choice = rng.Next(0, listLength);
        return mListCitas[choice];
    }

    private void SaveData()
    {
        string json = JsonConvert.SerializeObject(mListCitas, Formatting.Indented);
        File.WriteAllText(mDataStorageFilePath, json);
    }
}
