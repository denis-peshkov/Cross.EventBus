#!/bin/sh

# Downloads the shared .cursor configuration from ci-templates
# and synchronizes it with the parent directory of the current project.
# Only the .cursor directory is downloaded; temporary files are removed afterward.

set -e

# Create a temporary directory for the repository clone
tmp_dir=$(mktemp -d)

# Save the parent directory of the current working directory
original_dir="$(dirname "$PWD")"

# Remove temporary files when the script exits
cleanup() {
  rm -rf "$tmp_dir"
}

trap cleanup EXIT

# Clone the templates repository without downloading full history and file contents
git clone --depth 1 --filter=blob:none --sparse \
  https://github.com/denis-peshkov/ci-templates.git \
  "$tmp_dir"

(
  # Enter the temporary repository
  cd "$tmp_dir"

  # Checkout only the .cursor directory
  git sparse-checkout set .cursor

  # Validate source directory
  if [ ! -d "$tmp_dir/.cursor" ]; then
    echo "Error: .cursor directory not found in: $tmp_dir" >&2
    exit 1
  fi

  # Synchronize .cursor configuration with the target directory
  # Delete files in the target that do not exist in the source
  rsync -a --delete .cursor/ "$original_dir/.cursor/"
)
