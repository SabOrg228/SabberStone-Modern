#![windows_subsystem = "windows"]

use std::{
    io::{BufRead, BufReader},
    os::windows::process::CommandExt,
    process::{Command, Stdio},
};
use tauri::{Manager, WebviewUrl, WebviewWindowBuilder};

fn main() {
    tauri::Builder::default()
        .setup(|app| {
            let backend = app.path().resource_dir()?.join("backend/LabServer.exe");
            let mut child = Command::new(backend)
                .args(["--no-browser", "--desktop"])
                .creation_flags(0x08000000) // CREATE_NO_WINDOW
                .stdin(Stdio::piped())
                .stdout(Stdio::piped())
                .spawn()?;
            let mut line = String::new();
            let mut output = BufReader::new(child.stdout.take().unwrap());
            output.read_line(&mut line)?;
            let address = line
                .trim()
                .strip_prefix("Open http://127.0.0.1:")
                .ok_or("Lab server did not start")?;
            let url: tauri::Url = format!("http://127.0.0.1:{address}").parse()?;
            let origin = url.origin();
            WebviewWindowBuilder::new(app, "main", WebviewUrl::External(url))
                .title("SabberStone Lab")
                .inner_size(1280.0, 850.0)
                .on_navigation(move |next| next.origin() == origin)
                .build()?;
            // Keep stdin open until the desktop process exits.
            std::thread::spawn(move || {
                let _pipe = child.stdin.take();
                let _ = std::io::copy(&mut output, &mut std::io::sink());
                let _ = child.wait();
            });
            Ok(())
        })
        .run(tauri::generate_context!())
        .expect("Failed to start SabberStone Lab");
}
