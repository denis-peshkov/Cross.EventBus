#!/bin/sh

# Synchronizes the current project's .cursor configuration
# with a target directory.
#
# Usage:
#   ./set-cursor-local.sh /path/to/target-project

set -e

# Validate arguments
if [ "$#" -ne 1 ]; then
  echo "Usage: $0 <target-directory>" >&2
  exit 1
fi

source_dir="$PWD/.cursor"
target_dir="$1"

# Validate source directory
if [ ! -d "$source_dir" ]; then
  echo "Error: .cursor directory not found in current directory: $PWD" >&2
  exit 1
fi

# Create target .cursor directory if it doesn't exist
mkdir -p "$target_dir/.cursor"

# Synchronize .cursor configuration
rsync -a --delete \
  "$source_dir/" \
  "$target_dir/.cursor/"
