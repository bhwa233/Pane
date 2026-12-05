use crate::{clipboard, platform::http, storage};
use semver::Version;
use serde::{Deserialize, Serialize};
use sha2::{Digest, Sha256};
use std::{
    fs, io,
    path::{Path, PathBuf},
    process::Command,
};

pub const CURRENT_VERSION: &str = env!("CARGO_PKG_VERSION");
const DEFAULT_RELEASE_API: &str = "https://api.github.com/repos/bhwa233/Pane/releases/latest";

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct ReleaseInfo {
    pub version: String,
    pub notes: String,
    pub asset_name: Option<String>,
    pub asset_url: Option<String>,
    pub checksums_url: Option<String>,
    pub html_url: String,
}

#[derive(Deserialize)]
struct GithubRelease {
    tag_name: String,
    #[serde(default)]
    body: String,
    #[serde(default)]
    html_url: String,
    #[serde(default)]
    assets: Vec<GithubAsset>,
}

#[derive(Deserialize)]
struct GithubAsset {
    name: String,
    browser_download_url: String,
}

pub async fn check_latest(mirror_url: &str) -> clipboard::Result<Option<ReleaseInfo>> {
    let endpoint = if mirror_url.trim().is_empty() {
        DEFAULT_RELEASE_API.to_owned()
    } else {
        mirror_url.trim().to_owned()
    };
    let url = url::Url::parse(&endpoint)?;
    let mut response = http::request(
        &url,
        "GET",
        &[
            ("Accept", "application/vnd.github+json"),
            ("User-Agent", "spark233"),
        ],
        Vec::new(),
        None,
    )
    .await?;
    let body = response.read_all().await?;
    if response.status >= 400 {
        return Err(
            io::Error::other(format!("Update server returned HTTP {}", response.status)).into(),
        );
    }
    let release: GithubRelease = serde_json::from_slice(&body)?;
    let remote = parse_version(&release.tag_name)?;
    let current = parse_version(CURRENT_VERSION)?;
    if remote <= current {
        return Ok(None);
    }
    let asset = release.assets.iter().find(|a| {
        let name = a.name.to_ascii_lowercase();
        name == "spark233.exe"
            || name == "spark233-setup.exe"
            || (name.starts_with("spark233-setup-") && name.ends_with(".exe"))
    });
    let asset_name = asset.map(|a| a.name.clone());
    let asset_url = asset.map(|a| a.browser_download_url.clone());
    let checksums_url = release
        .assets
        .iter()
        .find(|a| a.name.eq_ignore_ascii_case("SHA256SUMS.txt"))
        .map(|a| a.browser_download_url.clone());
    Ok(Some(ReleaseInfo {
        version: remote.to_string(),
        notes: release.body,
        asset_name,
        asset_url,
        checksums_url,
        html_url: release.html_url,
    }))
}

pub fn parse_version(tag: &str) -> clipboard::Result<Version> {
    let cleaned = tag.trim().trim_start_matches(['v', 'V']);
    Ok(Version::parse(cleaned)?)
}

pub fn verify_sha256_sums(
    sums_text: &str,
    filename: &str,
    file_path: &Path,
) -> clipboard::Result<bool> {
    let expected = sums_text.lines().find_map(|line| {
        let mut parts = line.split_whitespace();
        let hash = parts.next()?;
        let name = parts.next()?.trim_start_matches('*');
        name.eq_ignore_ascii_case(filename)
            .then(|| hash.to_ascii_lowercase())
    });
    let Some(expected) = expected else {
        return Ok(false);
    };
    let bytes = fs::read(file_path)?;
    let digest = Sha256::digest(&bytes);
    let actual: String = digest.iter().map(|b| format!("{b:02x}")).collect();
    Ok(actual == expected)
}

async fn download_bytes(url_str: &str) -> clipboard::Result<Vec<u8>> {
    let url = url::Url::parse(url_str)?;
    let mut response =
        http::request(&url, "GET", &[("User-Agent", "spark233")], Vec::new(), None).await?;
    let body = response.read_all().await?;
    if response.status >= 400 {
        return Err(io::Error::other(format!(
            "Download returned HTTP {} for {url_str}",
            response.status
        ))
        .into());
    }
    Ok(body)
}

pub async fn download_and_stage_update(
    info: &ReleaseInfo,
    data_dir: &Path,
) -> clipboard::Result<PathBuf> {
    let asset_url = info
        .asset_url
        .as_deref()
        .ok_or_else(|| io::Error::other("Release has no downloadable Windows asset"))?;
    let checksums_url = info.checksums_url.as_deref().ok_or_else(|| {
        io::Error::other("Release is missing SHA256SUMS.txt; refusing unverified install")
    })?;
    let raw_name = info
        .asset_name
        .as_deref()
        .or_else(|| asset_url.rsplit('/').next())
        .unwrap_or("spark233.exe");
    let filename = Path::new(raw_name)
        .file_name()
        .and_then(|n| n.to_str())
        .ok_or_else(|| io::Error::other("Invalid update asset filename"))?;

    let sums_bytes = download_bytes(checksums_url).await?;
    let sums_text = String::from_utf8(sums_bytes)?;
    let asset_bytes = download_bytes(asset_url).await?;

    let updates_dir = data_dir.join("updates");
    fs::create_dir_all(&updates_dir)?;
    let staged = updates_dir.join(filename);
    storage::write_atomic(&staged, &asset_bytes)?;

    if !verify_sha256_sums(&sums_text, filename, &staged)? {
        let _ = fs::remove_file(&staged);
        return Err(io::Error::other(format!(
            "SHA-256 verification failed for {filename}; staged download removed"
        ))
        .into());
    }
    Ok(staged)
}

pub fn launch_staged_update(staged_path: &Path, data_dir: &Path) -> clipboard::Result<()> {
    let name = staged_path
        .file_name()
        .and_then(|n| n.to_str())
        .unwrap_or_default()
        .to_ascii_lowercase();
    if name.contains("setup") {
        Command::new(staged_path).spawn()?;
        return Ok(());
    }
    let current = std::env::current_exe()?;
    let pid = std::process::id();
    let script_path = data_dir.join("updates").join("apply-update.ps1");
    let esc = |p: &Path| p.to_string_lossy().replace('\'', "''");
    let script = format!(
        "$ErrorActionPreference = 'Stop'\r\n\
         try {{ Wait-Process -Id {pid} -ErrorAction SilentlyContinue }} catch {{}}\r\n\
         Copy-Item -LiteralPath '{}' -Destination '{}' -Force\r\n\
         Start-Process -FilePath '{}'\r\n",
        esc(staged_path),
        esc(&current),
        esc(&current)
    );
    storage::write_atomic(&script_path, script.as_bytes())?;
    Command::new("powershell.exe")
        .args([
            "-NoProfile",
            "-ExecutionPolicy",
            "Bypass",
            "-WindowStyle",
            "Hidden",
            "-File",
        ])
        .arg(&script_path)
        .spawn()?;
    Ok(())
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::io::{Read, Write};
    use std::net::TcpListener;

    #[test]
    fn verifies_sha256_sums_and_versions() {
        assert!(parse_version("v1.2.0").unwrap() > parse_version("0.1.0").unwrap());
        let dir = tempfile::tempdir().unwrap();
        let path = dir.path().join("spark233.exe");
        fs::write(&path, b"pane-binary-fixture").unwrap();
        let digest = Sha256::digest(b"pane-binary-fixture");
        let hex: String = digest.iter().map(|b| format!("{b:02x}")).collect();
        let sums = format!("{hex}  spark233.exe\n");
        assert!(verify_sha256_sums(&sums, "spark233.exe", &path).unwrap());
        assert!(!verify_sha256_sums(&sums, "other.exe", &path).unwrap());
    }

    #[test]
    fn downloads_and_verifies_release_asset_from_loopback() {
        let payload = b"pane-update-payload-v2".to_vec();
        let good_hex: String = Sha256::digest(&payload)
            .iter()
            .map(|b| format!("{b:02x}"))
            .collect();
        let good_sums = format!("{good_hex}  spark233.exe\n");
        let bad_sums =
            "0000000000000000000000000000000000000000000000000000000000000000  spark233.exe\n"
                .to_owned();

        let listener = TcpListener::bind("127.0.0.1:0").unwrap();
        let addr = listener.local_addr().unwrap();
        let payload_srv = payload.clone();
        let handle = std::thread::spawn(move || {
            for _ in 0..4 {
                let (mut stream, _) = listener.accept().unwrap();
                let mut buf = [0u8; 4096];
                let n = stream.read(&mut buf).unwrap_or(0);
                let req = String::from_utf8_lossy(&buf[..n]);
                let path = req
                    .lines()
                    .next()
                    .and_then(|l| l.split_whitespace().nth(1))
                    .unwrap_or("/");
                let body: Vec<u8> = match path {
                    "/spark233.exe" => payload_srv.clone(),
                    "/good-sums.txt" => good_sums.as_bytes().to_vec(),
                    "/bad-sums.txt" => bad_sums.as_bytes().to_vec(),
                    _ => Vec::new(),
                };
                let resp = format!(
                    "HTTP/1.1 200 OK\r\nContent-Length: {}\r\nConnection: close\r\n\r\n",
                    body.len()
                );
                let _ = stream.write_all(resp.as_bytes());
                let _ = stream.write_all(&body);
            }
        });

        let dir = tempfile::tempdir().unwrap();
        let good_info = ReleaseInfo {
            version: "9.9.9".to_owned(),
            notes: "test".to_owned(),
            asset_name: Some("spark233.exe".to_owned()),
            asset_url: Some(format!("http://{addr}/spark233.exe")),
            checksums_url: Some(format!("http://{addr}/good-sums.txt")),
            html_url: format!("http://{addr}/"),
        };
        let staged =
            futures_lite::future::block_on(download_and_stage_update(&good_info, dir.path()))
                .unwrap();
        assert_eq!(fs::read(&staged).unwrap(), payload);

        let bad_info = ReleaseInfo {
            checksums_url: Some(format!("http://{addr}/bad-sums.txt")),
            ..good_info
        };
        assert!(
            futures_lite::future::block_on(download_and_stage_update(&bad_info, dir.path()))
                .is_err()
        );
        handle.join().unwrap();
    }
}
