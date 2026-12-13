using NUnit.Framework;
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public static class breadItemList
{
    static float[] baguetteArgs = { 12000, 18000, 24000, 200, 500 };
    static float[] breadWheatArgs = { 25000, 35000, 45000, 150, 400 };
    static float[] breadRyeArgs = { 1000, 2000, 3000, 100, 300 };
    static float[] croissantArgs = { 2500, 4000, 5500, 100, 300 };
    static float[] croissantFilledArgs = { 5000, 8000, 11000, 80, 250 };
    static float[] cakeChocoArgs = { 65000, 85000, 105000, 10, 50 };
    static float[] cakeBerryArgs = { 30000, 40000, 50000, 10, 40 };
    static float[] eclairArgs = { 1500, 2500, 3500, 150, 400 };
    static float[] cakeHoneyArgs = { 3000, 5000, 7000, 120, 300 };
    static float[] cookieArgs = { 18000, 25000, 32000, 50, 150 };

    public static List<Item> possibleItems = new()
    {
        new Item(0, "Смартфон (6.5\", 128 ГБ)", baguetteArgs),
        new Item(1, "Смартфон (6.8\", 256 ГБ)", breadWheatArgs),
        new Item(2, "Наушники проводные", breadRyeArgs),
        new Item(3, "Наушники беспроводные", croissantArgs),
        new Item(4, "Умные часы", croissantFilledArgs),
        new Item(5, "Ноутбук игровой", cakeChocoArgs),
        new Item(6, "Планшет (11\", 256 ГБ)", cakeBerryArgs),
        new Item(7, "Мышь беспроводная", eclairArgs),
        new Item(8, "Клавиатура механическая", cakeHoneyArgs),
        new Item(9, "Монитор (27 дюймов)", cookieArgs)
    };
}