# StereoImageCropper.Cs

●本ソフトについて  
・立体視用の左右２つの画像を読み込み、４辺を切り落とし微調整するGUIツールです。  
・左右２枚の画像を同時にクロップします。同じ方向の辺および対象の辺で同時クロップします。  
・左右の画像を入れ替え(平行法・交差法)て表示確認ができます。  
・画像は３枚(左・右・左右結合)で出力されます。左右結合画像のみ補助点有無が選択できます。  

●実行方法・環境について  
・JavaからC#に移行しました。Windowsでのみ実行可能です。

  ・GUI起動後、立体視用の２つの画像を選択しD＆Dで読み込みます。  
　・２つの画像の解像度が異なる場合、画像を読み込むことができません。  
  ・クロップ数値は、上下左右の数値入力欄の内１つだけ入力したほうがわかりやすいです。  
  　左側の画像を基準に上下左右を入力してクロップします。  

・Windowsにて開発・テストしています。  
・.NET SDK:Version:10.0.404  

.NET / Windows Presentation Foundation (WPF)  
Copyright (c) .NET Foundation and Contributors  
License: MIT License  
https://github.com/dotnet/runtime  
https://github.com/dotnet/wpf  

●免責事項  
・作成者または著作権保持者は、本ソフトウエアの利用によって生じた損害の一切の責任を負わないものとします。  
・フリーソフトとして公開するため、MIT License　を適用します。  

.
