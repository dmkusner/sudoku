#!/usr/bin/env bash
set -euo pipefail

usage() {
    cat <<'EOF'
Usage: tools/bump-version.sh <major|minor|patch> [--commit] [--tag] [--push]

  --commit  Commit only Directory.Build.props
  --tag     Create an annotated v<version> tag (requires --commit)
  --push    Push the current branch and tag (requires --commit and --tag)
EOF
}

if (($# == 0)); then
    usage >&2
    exit 2
fi

component=$1
shift

commit=false
create_tag=false
push=false

while (($# > 0)); do
    case "$1" in
        --commit)
            commit=true
            ;;
        --tag)
            create_tag=true
            ;;
        --push)
            push=true
            ;;
        -h|--help)
            usage
            exit 0
            ;;
        *)
            printf 'Unknown option: %s\n' "$1" >&2
            usage >&2
            exit 2
            ;;
    esac
    shift
done

case "$component" in
    major|minor|patch) ;;
    *)
        printf 'Invalid version component: %s\n' "$component" >&2
        usage >&2
        exit 2
        ;;
esac

if [[ "$create_tag" == true && "$commit" != true ]]; then
    echo "--tag requires --commit so the tag points to the version bump commit." >&2
    exit 2
fi

if [[ "$push" == true && ( "$commit" != true || "$create_tag" != true ) ]]; then
    echo "--push requires --commit and --tag." >&2
    exit 2
fi

script_directory=$(cd -- "$(dirname -- "${BASH_SOURCE[0]}")" && pwd)
repository_root=$(git -C "$script_directory" rev-parse --show-toplevel)
props_path="$repository_root/Directory.Build.props"

if [[ ! -f "$props_path" ]]; then
    printf 'Could not find Directory.Build.props at %s\n' "$props_path" >&2
    exit 1
fi

current_version=$(sed -nE 's/^[[:space:]]*<Version>([^<]+)<\/Version>[[:space:]]*$/\1/p' "$props_path")
if [[ ! "$current_version" =~ ^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$ ]]; then
    printf 'Version "%s" is not a release SemVer (major.minor.patch).\n' "$current_version" >&2
    exit 1
fi

major=${BASH_REMATCH[1]}
minor=${BASH_REMATCH[2]}
patch=${BASH_REMATCH[3]}

case "$component" in
    major)
        major=$((major + 1))
        minor=0
        patch=0
        ;;
    minor)
        minor=$((minor + 1))
        patch=0
        ;;
    patch)
        patch=$((patch + 1))
        ;;
esac

new_version="$major.$minor.$patch"
assembly_version="$major.$minor.$patch.0"
tag_name="v$new_version"

if [[ "$create_tag" == true ]] && git -C "$repository_root" rev-parse -q --verify "refs/tags/$tag_name" >/dev/null; then
    printf 'Tag %s already exists.\n' "$tag_name" >&2
    exit 1
fi

for property in Version AssemblyVersion FileVersion InformationalVersion; do
    count=$(grep -Ec "<$property>[^<]*</$property>" "$props_path" || true)
    if [[ "$count" != 1 ]]; then
        printf 'Expected exactly one <%s> property in Directory.Build.props; found %s.\n' "$property" "${count:-0}" >&2
        exit 1
    fi
done

sed -E -i \
    -e "s#<Version>[^<]*</Version>#<Version>$new_version</Version>#" \
    -e "s#<AssemblyVersion>[^<]*</AssemblyVersion>#<AssemblyVersion>$assembly_version</AssemblyVersion>#" \
    -e "s#<FileVersion>[^<]*</FileVersion>#<FileVersion>$assembly_version</FileVersion>#" \
    -e "s#<InformationalVersion>[^<]*</InformationalVersion>#<InformationalVersion>$new_version</InformationalVersion>#" \
    "$props_path"

printf 'Bumped version: %s -> %s\n' "$current_version" "$new_version"

if [[ "$commit" == true ]]; then
    git -C "$repository_root" add -- Directory.Build.props
    git -C "$repository_root" commit \
        -m "Bump version to $new_version" \
        -m "Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>" \
        -- Directory.Build.props
    printf 'Created commit for %s\n' "$tag_name"
fi

if [[ "$create_tag" == true ]]; then
    git -C "$repository_root" tag -a "$tag_name" -m "Release $tag_name"
    printf 'Created annotated tag %s\n' "$tag_name"
fi

if [[ "$push" == true ]]; then
    branch=$(git -C "$repository_root" branch --show-current)
    if [[ -z "$branch" ]]; then
        echo "Cannot push from a detached HEAD." >&2
        exit 1
    fi

    git -C "$repository_root" push origin "$branch"
    git -C "$repository_root" push origin "$tag_name"
    printf "Pushed branch '%s' and tag %s\n" "$branch" "$tag_name"
fi
