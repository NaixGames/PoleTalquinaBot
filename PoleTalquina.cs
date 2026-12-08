using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using System.Diagnostics;
using System.IO;
using System.Web;
using System.Linq;
using System.Dynamic;

#if EXTERNAL_EDITOR
public class PoleTalquina : CPHInlineBase
#else
public class CPHInline
#endif
{
    private const string mDataStorageFilePath = "C://users//Public//StreamData//PoleTalquinaStore.json";
    private const string mRankingStorageFilePath = "C://users//Public//StreamData//PoleTalquinaRankingStore.json";
    Random rng = new Random();
    private int mMaxPoleTime = 7200; //7200 = 2 hours
    private int PoleTimeout = 0;
    private int Pole2Timeout = 0;
    private int Pole3Timeout = 0;
    private DateTime mStreamStartTime;
    private bool mDataLoaded = false;
    private Dictionary<string, int> mPoleValues;
    private Dictionary<string, int> mPole2Values;
    private Dictionary<string, int> mPole3Values;
    private bool mPoleTaken = false;
    private string mPoleUserTaker = "";
    private bool mPole2Taken = false;
    private string mPole2UserTaker = "";
    private bool mPole3Taken = false;
    private string mPole3UserTaker = "";
    private List<Tuple<int, string>> mTopRank = new();
    private List<Tuple<int, string>> mTop2Rank = new();
    private List<Tuple<int, string>> mTop3Rank = new();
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

        if (command == "!poletalquina2" || command == "!silvertalquino" || command == "!subpoletalquina")
        {
            if (!mPoleTaken)
            {
                result = "Aun no se han se han llevado ni la pole!";
            }
            else if (mPole2Taken)
            {
                result = mPole2UserTaker + " ya se llevo la subpole!";
            }
            else if (user == mPoleUserTaker)
            {
                result = user + " ya te llevaste un pole!";
            }
            else
            {
                if (((DateTime.Now - mStreamStartTime).TotalSeconds) > Pole2Timeout)
                {
                    mPole2Taken = true;
                    mPole2UserTaker = user;
                    result = mPole2UserTaker + " te has llevado la subpole!";
                    GivePole(user, 1);
                }
                else
                {
                    result = user + " aun no es hora de subpole.";
                }
            }
        }

        if (command == "!poletalquina3" || command == "!bronzetalquino" || command == "!failtalquina")
        {
            if (!mPoleTaken)
            {
                result = "Aun no se han se han llevado ni la pole!";
            }
            else if (!mPole2Taken)
            {
                result = "Aun no se han se han llevado ni la subpole!";
            }
            else if (mPole2Taken)
            {
                result = mPole2UserTaker + " ya se llevo la fail!";
            }
            else if (user == mPoleUserTaker || user == mPole2UserTaker)
            {
                result = user + " ya te llevaste un pole!";
            }
            else
            {
                if (((DateTime.Now - mStreamStartTime).TotalSeconds) > Pole3Timeout)
                {
                    mPole3Taken = true;
                    mPole3UserTaker = user;
                    result = mPole3UserTaker + " te has llevado la fail!";
                    GivePole(user, 2);
                }
                else
                {
                    result = user + " aun no es hora de fail.";
                }
            }
        }

        if (command == "!poleranking")
        {
            result = GiveTopRanking(mTopRank);
        }

        if (command == "!subpoleranking" || command == "!pole2ranking")
        {
            result = GiveTopRanking(mTop2Rank);
        }

        if (command == "!failranking" || command == "!pole3ranking")
        {
            result = GiveTopRanking(mTop3Rank);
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

    private void GivePole(string user, int level = 0)
    {
        switch (level)
        {
            case 1:
                DoPoleUpdate(user, mPole2Values, mTop2Rank);
                break;
            case 2:
                DoPoleUpdate(user, mPole3Values, mTop3Rank);
                break;
            default:
                DoPoleUpdate(user, mPoleValues, mTopRank);
                break;
        }
    }

    private void DoPoleUpdate(string user, Dictionary<string, int> poleValues, List<Tuple<int, string>> rankDict)
    {
        if (poleValues.Keys.Contains(user))
        {
            poleValues[user] += 1;
        }
        else
        {
            poleValues[user] = 1;
        }

        UpdateTopRank(user, poleValues, rankDict);
        SaveData();
    }

    public void GenerateDefaultPole()
    {
        GeneratePole(0, mMaxPoleTime);
    }

    public void GeneratePole(int minTime, int maxTime)
    {
        PoleTimeout = rng.Next(minTime, maxTime);
        Pole2Timeout = rng.Next(PoleTimeout, maxTime);
        Pole3Timeout = rng.Next(Pole2Timeout, maxTime);
        mPoleTaken = false;
        mPoleUserTaker = "";
        mPole2Taken = false;
        mPole2UserTaker = "";
        mPole3Taken = false;
        mPole3UserTaker = "";
    }

    public string GiveTopRanking(List<Tuple<int, string>> rankDict)
    {
        string result = "";
        foreach (Tuple<int, string> data in rankDict)
        {
            if (result.Length > 0)
            {
                result += "\n";
            }

            result += data.Item1 + " - " + data.Item2;
        }

        return result;
    }

    private void InitData()
    {
        CPH.LogInfo("Trying to get data");
        string text = File.ReadAllText(mDataStorageFilePath);
        var allPoleDict = JsonConvert.DeserializeObject<List<Dictionary<string, int>>>(text);
        mPoleValues = allPoleDict[0] as Dictionary<string, int>;
        mPole2Values = allPoleDict[1] as Dictionary<string, int>;
        mPole3Values = allPoleDict[2] as Dictionary<string, int>;
        text = File.ReadAllText(mRankingStorageFilePath);
        var allRanksDict = JsonConvert.DeserializeObject<List<List<Tuple<int, string>>>>(text);
        mTopRank = allRanksDict[0] as List<Tuple<int, string>>;
        if (mTopRank == null)
        {
            mTopRank = new List<Tuple<int, string>>();
        }

        mTop2Rank = allRanksDict[1] as List<Tuple<int, string>>;
        if (mTop2Rank == null)
        {
            mTop2Rank = new List<Tuple<int, string>>();
        }

        mTop3Rank = allRanksDict[2] as List<Tuple<int, string>>;
        if (mTop3Rank == null)
        {
            mTop3Rank = new List<Tuple<int, string>>();
        }

        mDataLoaded = true;
    }

    private void UpdateTopRank(string changedUser, Dictionary<string, int> poleValues, List<Tuple<int, string>> rank)
    {
        //Check if the user is already on rank
        for (int i = 0; i < rank.Count; i++)
        {
            if (rank[i].Item2 == changedUser)
            {
                //I hate the allocations this is doing
                rank[i] = new Tuple<int, string>(poleValues[changedUser], rank[i].Item2);
                if (i > 0 && rank[i - 1].Item1 < rank[i].Item1)
                {
                    //Swamp them
                    Tuple<int, string> buffer = rank[i - 1];
                    rank[i - 1] = rank[i];
                    rank[i] = buffer;
                }

                return;
            }
        }

        //If the rank is not full just add the person
        if (rank.Count < 5)
        {
            Tuple<int, string> newRank = new Tuple<int, string>(poleValues[changedUser], changedUser);
            rank.Add(newRank);
            return;
        }

        //If the rank is full, check if the person kicks the last one
        if (rank[4].Item1 < poleValues[changedUser])
        {
            Tuple<int, string> newRank = new Tuple<int, string>(poleValues[changedUser], changedUser);
            rank[4] = newRank;
            return;
        }
    }

    private void SaveData()
    {
        var poleValuesList = new[]
        {
            mPoleValues,
            mPole2Values,
            mPole3Values
        };
        string json = JsonConvert.SerializeObject(poleValuesList, Formatting.Indented);
        File.WriteAllText(mDataStorageFilePath, json);
        var rankValuesList = new[]
        {
            mTopRank,
            mTop2Rank,
            mTop3Rank
        };
        json = JsonConvert.SerializeObject(rankValuesList, Formatting.Indented);
        File.WriteAllText(mRankingStorageFilePath, json);
    }
}
