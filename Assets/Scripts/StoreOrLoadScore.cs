using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityCipher;

public class StoreOrLoadScore
{
    public static void initializePlayerPrefHS (string encryptionKey)
    {
        PlayerPrefs.SetString("Highscore", RijndaelEncryption.Encrypt("0", encryptionKey));
    }
    public static int GetScore (string encryptionKey)
    {
        int returnHS = int.Parse(RijndaelEncryption.Decrypt(PlayerPrefs.GetString("Highscore"), encryptionKey));
        return returnHS;
    }
    public static void SetNewHighScore(int newHighScore,string encryptionKey)
    {
        string encryptedScore = RijndaelEncryption.Encrypt(newHighScore.ToString(), encryptionKey);

        PlayerPrefs.SetString("Highscore", encryptedScore);
        
    }
}
