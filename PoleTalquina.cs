using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.Diagnostics;
using System.IO;
using System.Web;
using System.Linq;

#if EXTERNAL_EDITOR
public class UniqueClassName : CPHInlineBase
#else
public class CPHInline
#endif
{
    private const string mDataStorageFilePath = "D://StreamingThings//BotsData//PoleTalquinaStore.json";
    private const string mRankingStorageFilePath = "D://StreamingThings//BotsData//PoleTalquinaRankingStore.json";
    Random rng = new Random();
    private int mMaxPoleTime = 7200; //7200 = 2 hours
    private int PoleTimeout = 0;
    private DateTime mStreamStartTime;
    private bool mDataLoaded = false;
    private Dictionary<string, int> mPoleValues;
    private bool mPoleTaken = false;
    private string mPoleUserTaker = "";
    private List<Tuple<int, string>> mTopRank = new();
    public void Init()
    {
        InitData();
        mStreamStartTime = DateTime.Now;
        GenerateDefaultPole();
    }

    public void Dispose()
    {
        mPoleValues = null;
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
        // example:
        //var myInput = args["myInput"].ToString();
        //payload = HttpUtility.UrlEncode(myInput);
        }

        //Do the command
        string result = "";
        if (command == "!poletalquina" || command == "!goldtalquino")
        {
            if (mPoleTaken)
            {
                result = mPoleUserTaker + " ya se llevo la pole!";
            }
            else
            {
                if (((DateTime.Now - mStreamStartTime).TotalSeconds) > PoleTimeout)
                {
                    mPoleTaken = true;
                    mPoleUserTaker = user;
                    result = mPoleUserTaker + " te has llevado la pole!";
                    GivePole(user);
                }
                else
                {
                    result = user + " aun no es hora de pole.";
                }
            }
        }

        if (command == "!poleranking")
        {
            result = GiveTopRanking();
        }

        if (command == "!resetpole")
        {
            int minPoleTime = ((DateTime.Now - mStreamStartTime).Seconds);
            if (minPoleTime > mMaxPoleTime)
            {
                minPoleTime = mMaxPoleTime;
            }

            GeneratePole(minPoleTime, mMaxPoleTime);
            result = "La pole ha sido reiniciada!";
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

    private void GivePole(string user)
    {
        if (mPoleValues.Keys.Contains(user))
        {
            mPoleValues[user] += 1;
        }
        else
        {
            mPoleValues[user] = 1;
        }

        UpdateTopRank(user);
        SaveData();
    }

    public void GenerateDefaultPole()
    {
        GeneratePole(0, mMaxPoleTime);
    }

    public void GeneratePole(int minTime, int maxTime)
    {
        PoleTimeout = rng.Next(minTime, maxTime);
        mPoleTaken = false;
        mPoleUserTaker = "";
    }

    public string GiveTopRanking()
    {
        string result = "";
        foreach (Tuple<int, string> data in mTopRank)
        {
            if (result.Length > 0)
            {
                result += "\n";
            }

            result = data.Item1 + " - " + data.Item2;
        }

        return result;
    }

    private void InitData()
    {
        string text = File.ReadAllText(mDataStorageFilePath);
        mPoleValues = JsonConvert.DeserializeObject<Dictionary<string, int>>(text);
        if (mPoleValues == null)
        {
            mPoleValues = new Dictionary<string, int>();
        }

        text = File.ReadAllText(mRankingStorageFilePath);
        mTopRank = JsonConvert.DeserializeObject<List<Tuple<int, string>>>(text);
        if (mTopRank == null)
        {
            mTopRank = new List<Tuple<int, string>>();
        }

        mDataLoaded = true;
    }

    private void UpdateTopRank(string changedUser)
    {
        //Check if the user is already on rank
        for (int i = 0; i < mTopRank.Count; i++)
        {
            if (mTopRank[i].Item2 == changedUser)
            {
                //I hate the allocations this is doing
                mTopRank[i] = new Tuple<int, string>(mPoleValues[changedUser], mTopRank[i].Item2);
                if (i > 0 && mTopRank[i - 1].Item1 < mTopRank[i].Item1)
                {
                    //Swamp them
                    Tuple<int, string> buffer = mTopRank[i - 1];
                    mTopRank[i - 1] = mTopRank[i];
                    mTopRank[i] = buffer;
                }

                return;
            }
        }

        //If the rank is not full just add the person
        if (mTopRank.Count < 5)
        {
            Tuple<int, string> newRank = new Tuple<int, string>(mPoleValues[changedUser], changedUser);
            mTopRank.Add(newRank);
            return;
        }

        //If the rank is full, check if the person kicks the last one
        if (mTopRank[4].Item1 < mPoleValues[changedUser])
        {
            Tuple<int, string> newRank = new Tuple<int, string>(mPoleValues[changedUser], changedUser);
            mTopRank[4] = newRank;
            return;
        }
    }

    private void SaveData()
    {
        string json = JsonConvert.SerializeObject(mPoleValues, Formatting.Indented);
        File.WriteAllText(mDataStorageFilePath, json);
        json = JsonConvert.SerializeObject(mTopRank, Formatting.Indented);
        File.WriteAllText(mRankingStorageFilePath, json);
    }
}