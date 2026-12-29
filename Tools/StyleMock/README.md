# 風格確認圖

霓虹賭場主題還沒套用到遊戲之前，先用這裡的造型拼一張靜態畫面來確認風格。主題套用完這個資料夾就可以刪掉。

```bash
cd Tools/StyleMock
dotnet run -c Release -- "$PWD/out"
python3 compose.py
```

會產生 `mock.png`（整個畫面）和 `mock-hero.png`（主角特寫）。需要 Pillow：`pip install pillow`。
