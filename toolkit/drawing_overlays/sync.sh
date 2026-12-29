# merge origin/main keeping both sides' lines in shared text files, then push at once
cd /home/user/kerbach-engineering
for i in 1 2 3; do
 git fetch -q origin main; git merge --no-edit origin/main >/tmp/w/m.log 2>&1
 U=$(git diff --name-only --diff-filter=U); if [ -n "$U" ]; then echo "conflicts: $U"; exit 1; fi
 git push -q origin HEAD:main 2>&1|grep "rejected" || { git push -q origin HEAD:claude/project-thread-4du6sm 2>/dev/null; git fetch -q; echo pushed; git rev-parse HEAD origin/main; exit 0; }
done
