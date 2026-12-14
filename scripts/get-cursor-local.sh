#!/bin/sh

# Synchronizes a local .cursor configuration directory
# with the parent directory of the current working directory.
#
# Usage:
#   ./get-cursor-local.sh /path/to/source-project

set -e

# Validate arguments
if [ "$#" -ne 1 ]; then
  echo "Usage: $0 <directory-containing-.cursor>" >&2
  exit 1
fi

source_dir="$1"
target_dir="$(dirname "$PWD")"

# Validate source directory
if [ ! -d "$source_dir/.cursor" ]; then
  echo "Error: .cursor directory not found in: $source_dir" >&2
  exit 1
fi

# Synchronize .cursor configuration
rsync -a --delete \
  "$source_dir/.cursor/" \
  "$target_dir/.cursor/"
