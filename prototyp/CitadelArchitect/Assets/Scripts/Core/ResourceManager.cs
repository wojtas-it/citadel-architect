using UnityEngine;
using System;

public class ResourceManager : MonoBehaviour
{
    public static ResourceManager Instance { get; private set; }

    [Header("Resources")]
    public int drewno = 50;
    public int kamien = 30;
    public int zboze = 20;
    public int maka = 0;
    public int chleb = 0;
    public int jagody = 0;

    public event Action OnResourceChanged;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void AddResource(string resourceType, int amount)
    {
        switch (resourceType.ToLower())
        {
            case "drewno": drewno += amount; break;
            case "kamien": kamien += amount; break;
            case "zboze": zboze += amount; break;
            case "maka": maka += amount; break;
            case "chleb": chleb += amount; break;
            case "jagody": jagody += amount; break;
        }

        OnResourceChanged?.Invoke();
        Debug.Log($"+{amount} {resourceType}");
    }

    public bool RemoveResource(string resourceType, int amount)
    {
        int current = GetResourceAmount(resourceType);

        if (current < amount)
            return false;

        switch (resourceType.ToLower())
        {
            case "drewno": drewno -= amount; break;
            case "kamien": kamien -= amount; break;
            case "zboze": zboze -= amount; break;
            case "maka": maka -= amount; break;
            case "chleb": chleb -= amount; break;
            case "jagody": jagody -= amount; break;
        }

        OnResourceChanged?.Invoke();
        return true;
    }

    public int GetResourceAmount(string resourceType)
    {
        switch (resourceType.ToLower())
        {
            case "drewno": return drewno;
            case "kamien": return kamien;
            case "zboze": return zboze;
            case "maka": return maka;
            case "chleb": return chleb;
            case "jagody": return jagody;
            default: return 0;
        }
    }
}