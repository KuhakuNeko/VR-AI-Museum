README - Virtual AIoT Museum Project by Dimitris Kostadimas
=================================


Project Overview
----------------
This project implements a VR museum environment in Unity with integrated AI interaction, local speech processing, gaze tracking, movement logging, and a lightweight survey system.

It is hardware-agnostic and should work on any Windows PC and VR headset supported by Unity XR. (However, development and testing were performed using Oculus Quest 2 via Link/AirLink.)

The system runs several local background services (An ollama AI model server, speech modules, tracking utilities) and logs all interaction data locally on the user’s machine.

The purpose of these logs is to support experimentation in visitor behaviour analysis (especially by professional museologists), layout optimization, and adaptive museum design. You can provide the logs of your visit to an external LLM and with prompt engineering make it create statistical reports as well as suggest layout adaptations.

In addition to data collection, the museum includes a context-aware AI chatbot guide that allows visitors to ask questions about any exhibit. The guide generates high-quality, relevant explanations by using both the current exhibition context and retrieved knowledge from the system’s local memory.


Main Components
------------
- 3D Museum: A custom made 3D museum made for the app, honnoring Japan and those historically important Japanese artists.
- VR Interaction – Built with Unity XR Interaction Toolkit.
- Speech-to-Text – Whisper.cpp integrated through C# scripts.
- Text-to-Speech – Local TTS using windows powershell for real-time responses.
- AI Module – Custom C# integration that communicates with a local Ollama model via REST, injecting museum context, exhibit metadata, and behaviour-aware information (gaze, movement, user prompts) to generate highly relevant responses for the visitor.
- RAG System – Manual Retrieval-Augmented Generation pipeline that embeds documents, performs cosine-similarity search, and enriches the AI’s prompt with the most relevant chunks to improve exhibit-specific accuracy and contextual depth.
- Gaze Tracking – Customized gaze tracking script based on the GitHub project (https://github.com/tomazsaraiva/unity-gaze-interaction).
- Position & Event Logging – Continuous tracking of movement, gaze, and chat queries through custom C# scripts.
- Survey System – Custom HTML page that downloads responses per session (can be found on my personal website: https://dimitriskostadimas.gr/VR-AIoT-Museum-Survey.html).
- Automatic Naming & Parsing – Assigns IDs and parses responses into the HTML survey page.


Requirements
------------
- Operating System: Windows 10 (64 bit) or later / Mac OS with compatible Unity version (6000.2.8f1 or later recommended)
- VR Software: Any Unity XR–compatible PC VR headset (For oculus quest devices install Meta Quest Link).
- AI Model Server: Install and have an Ollama model running in the background (e.g., Deepseek v2 or Gemma2) Endpoint: "http://localhost:11434/api/generate".
- Nomic Embed Model: Install the an embedding model for Ollama (e.g. embeddinggemma or nomic-embed-text).
- Microphone: A microphone is required for the system to work. It is adviced to set your default microphone to be the one of the your VR headset through windows audio settings.
- Browser: Firefox is heavily recommended to be installed and set as the default browser as it allows for multiple files simultaneous downloads by default. In case you dont use Firefox make sure you browser allows you to download 2 or more files at once.
- Antivirus: If you see any issues with the application please run it as administrator and deactivate your antivirus software as as it might interrupt background processes. I recommed you disable any antivirus software before running the application to avoid any unexpected behaviour.


Usage Notes / Troubleshooting
-----------
- Gaze and movement logs are generated automatically inside the DimitrisKostadimas/Logs directory.
- On a fresh run, the player ID can be reset to start new visitor logs. This can be done by setting the number in the PlayerID.txt found in the DimitrisKostadimas/Logs folder to "1". Additionally you can delete any txt files in the gaze, journey, chat and survey folders.
- If you are missing log files ensure the project has write permission in the directory.
- If input is not recognized, confirm that the correct microphone is set as the default Windows input device.
- Ensure an Ollama model is running in the background before starting the application.
- All integrations are designed to work in real-time within the Unity environment as well as in the Windows OS Build.
- TTS currently only works on Windows systems.


Copyright
---------
© 2025 Dimitris Kostadimas. All rights reserved.
This project is proprietary. No redistribution or modification for commercial use without permission.
Third-party tools retain their respective licenses.