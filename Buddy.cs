using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.IO;
using System.Web;

#if EXTERNAL_EDITOR
public class Buddy : CPHInlineBase
#else
public class CPHInline
#endif
{
    private const string mDataStorageFilePath = "C://users//Public//StreamData//BuddyStore.json";
   
    private Dictionary<string, int> mBuddyValues;
    private Dictionary<string, int> mBuddiesThisStream; //Queria que esto fuera un HashSet pero no funciona :( 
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
        mBuddyValues = null;
        mBuddiesThisStream = null;
        mDataLoaded = false;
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
        if (command == "!buddy")
        {
            if (mBuddiesThisStream.ContainsKey(user))
            {
                result = user + " ya alimentaste a tu buddy este stream!";
            }
            else
            {
                result = IncreaseBuddyValue(user);
            }
        }

        if (command == "!checkbuddy")
        {
            result = GiveBuddyScoreText(user);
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
        mBuddyValues = JsonConvert.DeserializeObject<Dictionary<string, int>>(text);
        mBuddiesThisStream = new Dictionary<string, int>();
        mDataLoaded = true;
    }

    private string IncreaseBuddyValue(string user)
    {
        mBuddiesThisStream[user] = 1;

        if (mBuddyValues.ContainsKey(user))
        {
            mBuddyValues[user] = mBuddyValues[user] + 1;
        }
        else
        {
            mBuddyValues[user] = 1;
        }

        SaveData();

        return user + " has alimentado a tu buddy! Lo has alimentado " + mBuddyValues[user] + " veces.";
    }


    private string GiveBuddyScoreText(string user)
    {
        int buddyValue = 0;
        if (mBuddyValues.ContainsKey(user))
        {
            buddyValue = mBuddyValues[user];
        }
        return "Tu buddy ha sido alimentado " + buddyValue + " veces.";
    }

    private void SaveData()
    {
        string json = JsonConvert.SerializeObject(mBuddyValues, Formatting.Indented);
        File.WriteAllText(mDataStorageFilePath, json);
    }
}
