using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.Diagnostics;
using System.IO;
using System.Web;
using System.Linq;

#if EXTERNAL_EDITOR
public class MathBot : CPHInlineBase
#else
public class CPHInline
#endif
{
    private const string mDataStorageFilePath = "D://StreamingThings//BotsData//MathPointsStore.json";
    private const string mRankingStorageFilePath = "D://StreamingThings//BotsData//MathRankingStore.json";
    private bool mDataLoaded = false;
    private Dictionary<string, int> mMathPointsValues = new();
    private List<Tuple<int, string>> mMathPointsRank = new();
    public void Init()
    {
        InitData();
    }

    public void Dispose()
    {
        mDataLoaded = false;
    }

    public bool Execute()
    {
        if (!mDataLoaded)
        {
            CPH.LogWarn("Data not loaded for Math rank. Aborting");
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
        // example:
        //var myInput = args["myInput"].ToString();
        //payload = HttpUtility.UrlEncode(myInput);
        }

        //Do the command
        string result = "";
        if (command == "!darmathpoint")
        {
            if (payload != "")
            {
                result = GivePoint(payload);
            }
            else
            {
                result = "Usuario no encontrado";
            }
        }

        if (command == "!mathranking")
        {
            result = GiveTopRanking();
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

    private string GivePoint(string user)
    {
        if (mMathPointsValues.Keys.Contains(user))
        {
            mMathPointsValues[user] += 1;
        }
        else
        {
            mMathPointsValues[user] = 1;
        }

        UpdateTopRank(user);
        SaveData();
        return "Puntaje otorgado a " + user;
    }


    public string GiveTopRanking()
    {
        string result = "";
        foreach (Tuple<int, string> data in mMathPointsRank)
        {
            if (result.Length > 0)
            {
                result += "🪵";
            }

            result += data.Item1 + " - " + data.Item2;
        }

        return result;
    }

    private void InitData()
    {
        string text = File.ReadAllText(mDataStorageFilePath);
        mMathPointsValues = JsonConvert.DeserializeObject<Dictionary<string, int>>(text);
        if (mMathPointsValues == null)
        {
            mMathPointsValues = new Dictionary<string, int>();
        }

        text = File.ReadAllText(mRankingStorageFilePath);
        mMathPointsRank = JsonConvert.DeserializeObject<List<Tuple<int, string>>>(text);
        if (mMathPointsRank == null)
        {
            mMathPointsRank = new List<Tuple<int, string>>();
        }

        mDataLoaded = true;
    }

    private void UpdateTopRank(string changedUser)
    {
        //Check if the user is already on rank
        for (int i = 0; i < mMathPointsRank.Count; i++)
        {
            if (mMathPointsRank[i].Item2 == changedUser)
            {
                //I hate the allocations this is doing
                mMathPointsRank[i] = new Tuple<int, string>(mMathPointsValues[changedUser], mMathPointsRank[i].Item2);
                if (i > 0 && mMathPointsRank[i - 1].Item1 < mMathPointsRank[i].Item1)
                {
                    //Swamp them
                    Tuple<int, string> buffer = mMathPointsRank[i - 1];
                    mMathPointsRank[i - 1] = mMathPointsRank[i];
                    mMathPointsRank[i] = buffer;
                }

                return;
            }
        }

        //If the rank is not full just add the person
        if (mMathPointsRank.Count < 5)
        {
            Tuple<int, string> newRank = new Tuple<int, string>(mMathPointsValues[changedUser], changedUser);
            mMathPointsRank.Add(newRank);
            return;
        }

        //If the rank is full, check if the person kicks the last one
        if (mMathPointsRank[4].Item1 < mMathPointsValues[changedUser])
        {
            Tuple<int, string> newRank = new Tuple<int, string>(mMathPointsValues[changedUser], changedUser);
            mMathPointsRank[4] = newRank;
            return;
        }
    }

    private void SaveData()
    {
        string json = JsonConvert.SerializeObject(mMathPointsValues, Formatting.Indented);
        File.WriteAllText(mDataStorageFilePath, json);
        json = JsonConvert.SerializeObject(mMathPointsRank, Formatting.Indented);
        File.WriteAllText(mRankingStorageFilePath, json);
    }
}