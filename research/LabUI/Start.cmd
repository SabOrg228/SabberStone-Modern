@echo off
cd /d "%~dp0"
python -B lab.py
if errorlevel 1 pause
