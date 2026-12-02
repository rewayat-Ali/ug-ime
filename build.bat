@echo off
setlocal
set ROOT=%~dp0
set CSC=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%ROOT%bin" mkdir "%ROOT%bin"

echo [1/2] building UgIME.exe
"%CSC%" /nologo /platform:x64 /target:winexe /out:"%ROOT%bin\UgIME.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll "%ROOT%src\UeyTranslit.cs" "%ROOT%src\KeyHook.cs" "%ROOT%src\TextInjector.cs" "%ROOT%src\CandidateForm.cs" "%ROOT%src\FontHelper.cs" "%ROOT%src\FontPickerForm.cs" "%ROOT%src\Prefs.cs" "%ROOT%src\Phrases.cs" "%ROOT%src\PhrasesForm.cs" "%ROOT%src\KeyboardForm.cs" "%ROOT%src\TraditionalMap.cs" "%ROOT%src\KeymapForm.cs" "%ROOT%src\ToastForm.cs" "%ROOT%src\Lexicon.cs" "%ROOT%src\PetForm.cs" "%ROOT%src\Stats.cs" "%ROOT%src\UpdateService.cs" "%ROOT%src\NotifyToast.cs" "%ROOT%src\Program.cs"
if errorlevel 1 goto fail

echo [2/3] building StatsTest.exe
"%CSC%" /nologo /platform:x64 /target:exe /out:"%ROOT%bin\StatsTest.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll "%ROOT%src\FontHelper.cs" "%ROOT%src\Stats.cs" "%ROOT%src\NotifyToast.cs" "%ROOT%tests\StatsTest.cs"
if errorlevel 1 goto fail

echo [3/3] building TranslitTest.exe
"%CSC%" /nologo /platform:x64 /target:exe /out:"%ROOT%bin\TranslitTest.exe" "%ROOT%src\UeyTranslit.cs" "%ROOT%tests\TranslitTest.cs"
if errorlevel 1 goto fail

if not exist "%ROOT%bin\data" mkdir "%ROOT%bin\data"
copy /y "%ROOT%data\lexicon.txt" "%ROOT%bin\data\lexicon.txt" >nul

echo BUILD OK
exit /b 0

:fail
echo BUILD FAILED
exit /b 1



